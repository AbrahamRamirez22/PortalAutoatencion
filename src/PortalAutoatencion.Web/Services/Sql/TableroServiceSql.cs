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
                .Where(f => f.IdCliente == idCliente && !f.IsAnulado)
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
        public async Task<TableroOperacionesViewModel> ObtenerTableroOperacionesAsync(DateTime? desde = null, DateTime? hasta = null)
        {
            var ahora = HoraLocal.Ahora();
            var (d, h) = ResolverPeriodo(ahora, desde, hasta);

            var lotesPorVencer = await _existencias.CantidadLotesPorvencerAsync();

            var pendientes = await ObtenerCitasAsync(c => c.Estado == "Pendiente");

            return new TableroOperacionesViewModel
            {
                Indicadores = await CalcularIndicadoresAsync(ahora, d, h),
                Desde = d,
                Hasta = h,

                ClientesActivos = _db.Clientes.Count(c => c.IsPortalActivo),
                CitasPorAprobar = pendientes.Count,
                LotesPorVencer = lotesPorVencer,

                CitasPendientes = pendientes,
            };
        }

        // Sin fechas: mes calendario de "ahora". Con solo "desde": hasta el fin de ese mes.
        private static (DateTime Desde, DateTime Hasta) ResolverPeriodo(DateTime ahora, DateTime? desde, DateTime? hasta)
        {
            var d = (desde ?? new DateTime(ahora.Year, ahora.Month, 1)).Date;
            var h = (hasta ?? d.AddMonths(1).AddDays(-1)).Date;
            return (d, h);
        }
        // ============================================================
        // INDICADORES DE LOS OBJETIVOS (apartado 2.1 del informe)
        // Se miden sobre el MES CALENDARIO de "ahora" (hora de Lima).
        // ============================================================

        // Módulos de la Bitácora que corresponden a consultas del cliente en el portal
        private static readonly string[] ModulosConsultaCliente = ["Existencias", "Ingresos", "Despachos", "Facturas"];

        public async Task<List<IndicadorItem>> CalcularIndicadoresAsync(DateTime ahora, DateTime? desde = null, DateTime? hasta = null)
        {
            var (d, h) = ResolverPeriodo(ahora, desde, hasta);
            var inicio = d;                 // inclusive
            var fin = h.AddDays(1);         // exclusivo: el día "hasta" entra completo

            return
            [
                await CalcularPcrAsync(ahora, inicio, fin),
                await CalcularPaAsync(inicio, fin),
                await CalcularPcaAsync(ahora, inicio, fin),
                await CalcularPclAsync(inicio, fin),
            ];
        }

        // PCR = (REP / RCP) × 100
        // RCP: reportes comprometidos del mes (su fecha límite cae en el mes y ya venció o ya se envió).
        // REP: de ellos, los enviados con FechaEnvio dentro de la fecha límite.
        private async Task<IndicadorItem> CalcularPcrAsync(DateTime ahora, DateTime inicio, DateTime fin)
        {
            var ejecuciones = await _db.Set<EjecucionReporte>()
                .AsNoTracking()
                .Where(e => e.FechaLimite >= inicio && e.FechaLimite < fin
                         && (e.FechaLimite <= ahora || e.Estado == "Enviado"))
                .Select(e => new { e.Estado, e.FechaLimite, e.FechaEnvio })
                .ToListAsync();

            var rcp = ejecuciones.Count;
            var rep = ejecuciones.Count(e => e.Estado == "Enviado"
                                          && e.FechaEnvio != null
                                          && e.FechaEnvio <= e.FechaLimite);

            return IndicadorItem.Desde("PCR", "Reportes periódicos enviados en plazo", 100, rep, rcp);
        }

        // PA = [CAP / (CAP + SCT)] × 100
        // CAP: consultas exitosas de usuarios Cliente en el portal (Bitácora, acciones "Consultar ...").
        // SCT: consultas registradas por correo o WhatsApp (SolicitudConsultaTradicional).
        private async Task<IndicadorItem> CalcularPaAsync(DateTime inicio, DateTime fin)
        {
            var cap = await (from b in _db.Bitacoras.AsNoTracking()
                             join u in _db.UsuarioPortals.AsNoTracking() on b.IdUsuarioPortal equals (int?)u.IdUsuarioPortal
                             where u.Perfil == "Cliente"
                                   && b.Resultado == "Exitoso"
                                   && b.FechaHora >= inicio && b.FechaHora < fin
                                   && b.Accion.StartsWith("Consultar")
                                   && ModulosConsultaCliente.Contains(b.Modulo)
                             select b.IdBitacora).CountAsync();

            var sct = await _db.SolicitudConsultaTradicionals
                .AsNoTracking()
                .CountAsync(s => s.FechaSolicitud >= inicio && s.FechaSolicitud < fin);

            return IndicadorItem.Desde("PA", "Consultas resueltas en el portal", 60, cap, cap + sct);
        }

        // PCA = (LAE / LAV) × 100
        // LAV: órdenes en depósito aduanero con saldo que alcanzaron el umbral de alguna regla activa
        //      (vencen entre el inicio del mes y hoy + el mayor umbral activo).
        // LAE: de ellas, las que tienen una alerta enviada.
        // El saldo se calcula igual que en AlertaAduaneraServiceSql: ingresado menos entregado (constancias).
        private async Task<IndicadorItem> CalcularPcaAsync(DateTime ahora, DateTime inicio, DateTime fin)
        {
            var umbrales = await _db.Set<ReglaAlertaPermanencium>()
                .AsNoTracking()
                .Where(r => r.IsActivo)
                .Select(r => r.DiasAnticipacion)
                .ToListAsync();

            if (umbrales.Count == 0)
                return IndicadorItem.Desde("PCA", "Ingresos aduaneros con alerta emitida", 100, 0, 0);

            var desde = DateOnly.FromDateTime(inicio);
            var hoy = DateOnly.FromDateTime(ahora);
            var ultimoDia = DateOnly.FromDateTime(fin).AddDays(-1);
            var corte = ultimoDia < hoy ? ultimoDia : hoy;     // no medir el futuro
            var limite = corte.AddDays(umbrales.Max());

            var idsOrden = await _db.OrdenIngresos
                .AsNoTracking()
                .Where(o => o.IsAduanero
                         && o.FechaVencimientoRegimen != null
                         && o.FechaVencimientoRegimen >= desde
                         && o.FechaVencimientoRegimen <= limite)
                .Select(o => o.IdOrdenIngreso)
                .ToListAsync();

            if (idsOrden.Count == 0)
                return IndicadorItem.Desde("PCA", "Ingresos aduaneros con alerta emitida", 100, 0, 0);

            var detalle = await _db.DetOrdenIngresos
                .AsNoTracking()
                .Where(d => idsOrden.Contains(d.IdOrdenIngreso))
                .Select(d => new { d.IdDetOrdenIngreso, d.IdOrdenIngreso, d.CantidadBulto })
                .ToListAsync();

            var idsDet = detalle.Select(d => d.IdDetOrdenIngreso).ToList();

            var entregado = await (from dc in _db.DetConstanciaEntregas.AsNoTracking()
                                   join da in _db.DetAutorizacionRetiros.AsNoTracking()
                                        on dc.IdDetAutorizacionRetiro equals da.IdDetAutorizacionRetiro
                                   where idsDet.Contains(da.IdDetOrdenIngreso)
                                   group dc by da.IdDetOrdenIngreso into g
                                   select new { Id = g.Key, Total = g.Sum(x => x.CantidadBulto) })
                                  .ToDictionaryAsync(x => x.Id, x => x.Total);

            var idsConSaldo = detalle
                .GroupBy(d => d.IdOrdenIngreso)
                .Where(g => g.Sum(d => Math.Max(0m, d.CantidadBulto - (entregado.TryGetValue(d.IdDetOrdenIngreso, out var e) ? e : 0m))) > 0)
                .Select(g => g.Key)
                .ToList();

            var idsConAlerta = await _db.AlertaVencimientoAduaneros
                .AsNoTracking()
                .Where(a => idsConSaldo.Contains(a.IdOrdenIngreso) && a.Estado == "Enviada")
                .Select(a => a.IdOrdenIngreso)
                .Distinct()
                .ToListAsync();

            return IndicadorItem.Desde("PCA", "Ingresos aduaneros con alerta emitida", 100, idsConAlerta.Count, idsConSaldo.Count);
        }

        // PCL = (CSP / CTG) × 100
        // CTG: citas del mes (por la fecha de la cita), de cualquier canal, sin contar las canceladas.
        // CSP: de ellas, las solicitadas por el portal.
        private async Task<IndicadorItem> CalcularPclAsync(DateTime inicio, DateTime fin)
        {
            var desde = DateOnly.FromDateTime(inicio);
            var hasta = DateOnly.FromDateTime(fin);

            var canales = await _db.Cita
                .AsNoTracking()
                .Where(c => c.Fecha >= desde && c.Fecha < hasta && c.Estado != "Cancelada")
                .Select(c => c.Canal)
                .ToListAsync();

            return IndicadorItem.Desde("PCL", "Citas solicitadas por el portal", 70,
                canales.Count(c => c == "Portal"), canales.Count);
        }
    }
}
