using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Existencias;
using PortalAutoatencion.Web.Models.Tablero;
using System.Linq.Expressions;
using static PortalAutoatencion.Web.Services.Fake.DatosPrueba;

namespace PortalAutoatencion.Web.Services.Sql
{
    public class TableroServiceSql : ITableroService
    {
        private static DateTime Hoy => DateTime.Today;
        private readonly PortalDbContext _db;
        private readonly IExistenciaService _existencias;
        private readonly IIngresoService _ingresos;
        private readonly IDespachoService _despachos;

        public TableroServiceSql(PortalDbContext db, IExistenciaService existencias, IIngresoService ingresos, IDespachoService despachos)
        {
            _db = db;
            _existencias = existencias;
            _ingresos = ingresos;
            _despachos = despachos;
        }

        // ------------------------------------------------------------
        // Tablero del cliente (todo calculado desde sus datos)
        // ------------------------------------------------------------
        public async Task<TableroClienteViewModel> ObtenerTableroClienteAsync(int idCliente)
        {
            var hoy = DateOnly.FromDateTime(Hoy);

            // 1. Existencias
            var existencias = await _existencias.ObtenerExistenciasAsync(idCliente);
            var ordenes = OrdenExistencia.Agrupar(existencias);

            // 2. Saldo de facturas
            var saldos = await _db.Facturados
                .AsNoTracking()
                .Where(f => f.IdCliente == idCliente)
                .GroupBy(f => f.IdMonedaNavigation.CodigoMoneda)
                .Select(g => new { Moneda = g.Key, Saldo = g.Sum(f => f.Saldo) })
                .ToListAsync();

            // 3. Últimos 6 ingresos: UNA consulta, solo las líneas necesarias
            var ingresos = await _db.DetOrdenIngresos
                .AsNoTracking()
                .Where(d => d.IdOrdenIngresoNavigation.IdCliente == idCliente)
                .OrderByDescending(d => d.IdOrdenIngresoNavigation.FechaIngreso)
                .Take(6)
                .Select(d => new MovimientoItem
                {
                    FechaHora = d.IdOrdenIngresoNavigation.FechaIngreso,
                    TipoMovimiento = "Ingreso",
                    Producto = d.IdProductoNavigation.Descripcion1,
                    Lote = d.Lote ?? "",
                    Cantidad = d.CantidadBulto,
                    Documento = d.IdOrdenIngresoNavigation.Correlativo,
                })
                .ToListAsync();

            // 4. Últimos 6 despachos entregados: UNA consulta
            var despachos = await _db.DetConstanciaEntregas
                .AsNoTracking()
                .Where(c => c.IdConstanciaEntregaNavigation
                             .IdAutorizacionRetiroNavigation.IdCliente == idCliente)
                .OrderByDescending(c => c.IdConstanciaEntregaNavigation.FechaConstancia)
                .Take(6)
                .Select(c => new MovimientoItem
                {
                    FechaHora = c.IdConstanciaEntregaNavigation.FechaConstancia,
                    TipoMovimiento = "Despacho",
                    Producto = c.IdDetAutorizacionRetiroNavigation
                                .IdDetOrdenIngresoNavigation.IdProductoNavigation.Descripcion1,
                    Lote = c.IdDetAutorizacionRetiroNavigation
                            .IdDetOrdenIngresoNavigation.Lote ?? "",
                    Cantidad = c.CantidadBulto,
                    Documento = c.IdConstanciaEntregaNavigation.Correlativo,
                })
                .ToListAsync();

            // 5. Próximas citas del cliente: filtradas y limitadas en SQL
            var proximasCitas = await ObtenerCitasAsync(c =>
                c.IdCliente == idCliente
                && c.Fecha >= hoy
                && (c.Estado == "Aprobada" || c.Estado == "Pendiente"),
                max: 4);
            /*var citas = await (from c in _db.Cita.AsNoTracking()
                               where c.IdCliente == idCliente
                                  && c.Fecha >= hoy
                                  && (c.Estado == "Aprobada" || c.Estado == "Pendiente")
                               join f in _db.FranjaHoraria on c.IdFranjaHoraria equals f.IdFranjaHoraria
                               join cl in _db.Clientes on c.IdCliente equals cl.IdCliente
                               orderby c.Fecha, f.HoraInicio
                               select new
                               {
                                   c.IdCita,
                                   c.Codigo,
                                   cl.NombreCliente,
                                   c.Fecha,
                                   f.HoraInicio,
                                   c.TipoOperacion,
                                   c.PlacaVehiculo,
                                   c.NombreConductor,
                                   c.LicenciaConductor,
                                   c.Estado
                               })
                              .Take(4)
                              .ToListAsync();*/

            var nombreCliente = await _db.Clientes
                .AsNoTracking()
                .Where(c => c.IdCliente == idCliente)
                .Select(c => c.NombreCliente)
                .FirstAsync();

            return new TableroClienteViewModel
            {
                NombreCliente = nombreCliente,
                ProductosEnAlmacen = existencias.Count,
                BultosEnAlmacen = existencias.Sum(e => e.SaldoBultos),
                OrdenesPorVencer = ordenes.Count(o => o.Estado == EstadoAduanero.PorVencer),
                SaldoPendientePen = saldos.FirstOrDefault(s => s.Moneda == "PEN")?.Saldo ?? 0,
                SaldoPendienteUsd = saldos.FirstOrDefault(s => s.Moneda == "USD")?.Saldo ?? 0,

                OrdenesPlazo = ordenes.Where(o => o.EsAduanero).Take(6).ToList(),

                ProximasCitas = proximasCitas,

                UltimosMovimientos = ingresos.Concat(despachos)
                    .OrderByDescending(m => m.FechaHora)
                    .Take(6)
                    .ToList(),
            };
        }

        // --- Citas con su franja y cliente (JOIN Cita + FranjaHoraria + Clientes), ordenadas ---
        private async Task<List<CitaItem>> ObtenerCitasAsync(Expression<Func<Citum, bool>> filtro, int? max = null)
        {
            var query = from c in _db.Cita.AsNoTracking().Where(filtro)   // filtro se traduce a SQL
                        join f in _db.FranjaHoraria on c.IdFranjaHoraria equals f.IdFranjaHoraria
                        join cl in _db.Clientes on c.IdCliente equals cl.IdCliente
                        orderby c.Fecha, f.HoraInicio
                        select new
                        {
                            c.IdCita,
                            c.Codigo,
                            cl.NombreCliente,
                            c.Fecha,
                            f.HoraInicio,
                            c.TipoOperacion,
                            c.PlacaVehiculo,
                            c.NombreConductor,
                            c.LicenciaConductor,
                            c.Estado,
                        };

            var datos = max.HasValue
                ? await query.Take(max.Value).ToListAsync()
                : await query.ToListAsync();

            return datos.Select(x => new CitaItem
            {
                IdCita = x.IdCita,
                Codigo = x.Codigo,
                NombreCliente = x.NombreCliente,
                Fecha = x.Fecha.ToDateTime(TimeOnly.MinValue),
                HoraInicio = x.HoraInicio.ToTimeSpan(),
                TipoOperacion = x.TipoOperacion,
                PlacaVehiculo = x.PlacaVehiculo,
                NombreConductor = x.NombreConductor,
                LicenciaConductor = x.LicenciaConductor,
                Estado = x.Estado,
            }).ToList();
        }
        /* private List<(int IdCliente, CitaItem Item)> CitasConHora()
         {
             var datos = (from c in _db.Cita
                          join f in _db.FranjaHoraria on c.IdFranjaHoraria equals f.IdFranjaHoraria
                          join cl in _db.Clientes on c.IdCliente equals cl.IdCliente
                          orderby c.Fecha, f.HoraInicio
                          select new
                          {
                              c.IdCliente,
                              c.IdCita,
                              c.Codigo,
                              cl.NombreCliente,
                              c.Fecha,
                              f.HoraInicio,
                              c.TipoOperacion,
                              c.PlacaVehiculo,
                              c.NombreConductor,
                              c.LicenciaConductor,
                              c.Estado,
                          })
                         .ToList();

             return datos
                 .Select(x => (x.IdCliente, new CitaItem
                 {
                     IdCita = x.IdCita,
                     Codigo = x.Codigo,
                     NombreCliente = x.NombreCliente,
                     Fecha = x.Fecha.ToDateTime(TimeOnly.MinValue),
                     HoraInicio = x.HoraInicio.ToTimeSpan(),
                     TipoOperacion = x.TipoOperacion,
                     PlacaVehiculo = x.PlacaVehiculo,
                     NombreConductor = x.NombreConductor,
                     LicenciaConductor = x.LicenciaConductor,
                     Estado = x.Estado,
                 }))
                 .ToList();
         }*/


        // ------------------------------------------------------------
        // Tablero del Operador de Almacén (citas de hoy)
        // ------------------------------------------------------------
        public async Task<TableroAlmacenViewModel> ObtenerTableroAlmacenAsync()
        {
            /*return Task.FromResult(new TableroAlmacenViewModel
            {
                CitasHoy = CitasConHora()
                    .Where(c => c.Item.Fecha == Hoy && (c.Item.Estado == "Aprobada" || c.Item.Estado == "Atendida"))
                    .Select(c => c.Item)
                    .ToList(),
            });*/
            var hoy = DateOnly.FromDateTime(Hoy);

            return new TableroAlmacenViewModel
            {
                CitasHoy = await ObtenerCitasAsync(c =>
                    c.Fecha == hoy && (c.Estado == "Aprobada" || c.Estado == "Atendida")),
            };
        }


        // ------------------------------------------------------------
        // Tablero de operaciones (Administrador)
        // ------------------------------------------------------------
        public async Task<TableroOperacionesViewModel> ObtenerTableroOperacionesAsync()
        {
            // Órdenes por vencer de todos los clientes (por orden, igual que Existencias)
           // var lotesPorVencer = 0;
            /*foreach (var cliente in _db.Clientes)
            {
                lotesPorVencer += OrdenExistencia.Agrupar(await _existencias.ObtenerExistenciasAsync(cliente.IdCliente))
                    .Count(o => o.Estado == EstadoAduanero.PorVencer);
            }*/
            /*var clientes = await _db.Clientes
                .AsNoTracking()
                .Select(c => c.IdCliente)
                .ToListAsync();

            foreach (var idCliente in clientes)
            {
                var existencias = await _existencias
                    .ObtenerExistenciasAsync(idCliente, null,true);

                var ordenes = OrdenExistencia.Agrupar(existencias);

                lotesPorVencer += ordenes.Count(
                    o => o.Estado == EstadoAduanero.PorVencer);
            }*/
            var lotesPorVencer = await _existencias.CantidadLotesPorvencerAsync();

            var pendientes = await ObtenerCitasAsync(c => c.Estado == "Pendiente");
            /*var pendientes = CitasConHora()
                .Where(c => c.Item.Estado == "Pendiente")
                .Select(c => c.Item)
                .ToList();*/


            return new TableroOperacionesViewModel
            {
                // Valores de ejemplo; el backend los calcula con las consultas
                // del Bloque D de Script_TestBD (nombres según los OE rev02)
                Indicadores =
                [
                    new() { Codigo = "PCR", Nombre = "Reportes periódicos enviados en plazo",  Valor = 75,  Meta = 100 },
                    new() { Codigo = "PA",  Nombre = "Consultas resueltas en el portal",       Valor = 98,  Meta = 60 },
                    new() { Codigo = "PCA", Nombre = "Ingresos aduaneros con alerta emitida",  Valor = 100, Meta = 100 },
                    new() { Codigo = "PCL", Nombre = "Citas solicitadas por el portal",        Valor = 71,  Meta = 70 },
                ],

                ClientesActivos = _db.Clientes.Count(c => c.IsPortalActivo),
                CitasPorAprobar = pendientes.Count,
                LotesPorVencer = lotesPorVencer,

                CitasPendientes = pendientes,
            };
        }
    }
}
