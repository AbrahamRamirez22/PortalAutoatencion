// ============================================================
// TableroServiceFake
// Tableros calculados desde DatosPrueba y desde los mismos
// servicios de Existencias, Ingresos y Despachos, para que los
// números cuadren entre pantallas.
// ============================================================

using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Existencias;
using PortalAutoatencion.Web.Models.Tablero;
using static PortalAutoatencion.Web.Services.Fake.DatosPrueba;

namespace PortalAutoatencion.Web.Services.Fake;

public class TableroServiceFake : ITableroService
{
    private static DateTime Hoy => DateTime.Today;

    private readonly IExistenciaService _existencias;
    private readonly IIngresoService _ingresos;
    private readonly IDespachoService _despachos;

    public TableroServiceFake(IExistenciaService existencias, IIngresoService ingresos, IDespachoService despachos)
    {
        _existencias = existencias;
        _ingresos = ingresos;
        _despachos = despachos;
    }

    // ------------------------------------------------------------
    // Tablero del cliente (todo calculado desde sus datos)
    // ------------------------------------------------------------
    public async Task<TableroClienteViewModel> ObtenerTableroClienteAsync(int idCliente)
    {
        var existencias = await _existencias.ObtenerExistenciasAsync(idCliente);
        var ordenes = OrdenExistencia.Agrupar(existencias);   // mismo criterio que la pantalla Existencias
        var facturas = Facturados.Where(f => f.IdCliente == idCliente).ToList();

        // Últimos movimientos: líneas de ingreso + líneas entregadas
        var ingresos = new List<MovimientoItem>();
        foreach (var o in await _ingresos.ObtenerOrdenesAsync(idCliente))
        {
            var detalle = await _ingresos.ObtenerDetalleAsync(idCliente, o.IdOrdenIngreso);
            ingresos.AddRange(detalle!.Lineas.Select(l => new MovimientoItem
            {
                FechaHora = o.FechaIngreso,
                TipoMovimiento = "Ingreso",
                Producto = l.Producto,
                Lote = l.Lote,
                Cantidad = l.CantidadBultos,
                Documento = o.NumeroOrden,
            }));
        }

        var detallesDespacho = new List<Models.Despachos.DespachoDetalleViewModel>();
        foreach (var d in (await _despachos.ObtenerDespachosAsync(idCliente)).Where(d => d.TieneConstancia))
        {
            detallesDespacho.Add((await _despachos.ObtenerDetalleAsync(idCliente, d.IdAutorizacionRetiro))!);
        }

        var despachos = detallesDespacho
            .SelectMany(d => d.Lineas.Select(l => new MovimientoItem
            {
                FechaHora = d.FechaConstancia!.Value,
                TipoMovimiento = "Despacho",
                Producto = l.Producto,
                Lote = l.Lote,
                Cantidad = l.BultosEntregados,
                Documento = d.NumeroConstancia!,
            }));

        return new TableroClienteViewModel
        {
            NombreCliente = Clientes.First(c => c.IdCliente == idCliente).NombreCliente,

            ProductosEnAlmacen = existencias.Count,
            BultosEnAlmacen = existencias.Sum(e => e.SaldoBultos),
            OrdenesPorVencer = ordenes.Count(o => o.Estado == EstadoAduanero.PorVencer),
            SaldoPendientePen = facturas.Where(f => f.Moneda == "PEN").Sum(f => f.Saldo),
            SaldoPendienteUsd = facturas.Where(f => f.Moneda == "USD").Sum(f => f.Saldo),

            // Solo mercadería en depósito aduanero, la más urgente primero
            OrdenesPlazo = ordenes
                .Where(o => o.EsAduanero)
                .Take(6)
                .ToList(),

            // Citas activas desde hoy
            ProximasCitas = CitasConHora()
                .Where(c => c.IdCliente == idCliente && c.Item.Fecha >= Hoy
                         && (c.Item.Estado == "Aprobada" || c.Item.Estado == "Pendiente"))
                .Select(c => c.Item)
                .Take(4)
                .ToList(),

            UltimosMovimientos = ingresos.Concat(despachos)
                .OrderByDescending(m => m.FechaHora)
                .Take(6)
                .ToList(),
        };
    }

    // ------------------------------------------------------------
    // Tablero de operaciones (Administrador)
    // ------------------------------------------------------------
    public async Task<TableroOperacionesViewModel> ObtenerTableroOperacionesAsync()
    {
        // Órdenes por vencer de todos los clientes (por orden, igual que Existencias)
        var lotesPorVencer = 0;
        foreach (var cliente in Clientes)
        {
            lotesPorVencer += OrdenExistencia.Agrupar(await _existencias.ObtenerExistenciasAsync(cliente.IdCliente))
                .Count(o => o.Estado == EstadoAduanero.PorVencer);
        }

        var pendientes = CitasConHora()
            .Where(c => c.Item.Estado == "Pendiente")
            .Select(c => c.Item)
            .ToList();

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

            ClientesActivos = Clientes.Count(c => c.IsPortalActivo),
            CitasPorAprobar = pendientes.Count,
            LotesPorVencer = lotesPorVencer,

            CitasPendientes = pendientes,
        };
    }

    // ------------------------------------------------------------
    // Tablero del Operador de Almacén (citas de hoy)
    // ------------------------------------------------------------
    public Task<TableroAlmacenViewModel> ObtenerTableroAlmacenAsync()
    {
        return Task.FromResult(new TableroAlmacenViewModel
        {
            CitasHoy = CitasConHora()
                .Where(c => c.Item.Fecha == Hoy && (c.Item.Estado == "Aprobada" || c.Item.Estado == "Atendida"))
                .Select(c => c.Item)
                .ToList(),
        });
    }

    // --- Citas con su franja y cliente (JOIN Cita + FranjaHoraria + Clientes), ordenadas ---
    private static List<(int IdCliente, CitaItem Item)> CitasConHora() =>
        (from c in Citas
         join f in Franjas on c.IdFranjaHoraria equals f.IdFranjaHoraria
         join cl in Clientes on c.IdCliente equals cl.IdCliente
         orderby c.Fecha, f.HoraInicio
         select (c.IdCliente, new CitaItem
         {
             IdCita = c.IdCita,
             Codigo = c.Codigo,
             NombreCliente = cl.NombreCliente,
             Fecha = c.Fecha,
             HoraInicio = f.HoraInicio,
             TipoOperacion = c.TipoOperacion,
             PlacaVehiculo = c.PlacaVehiculo,
             NombreConductor = c.NombreConductor,
             LicenciaConductor = c.LicenciaConductor,
             Estado = c.Estado,
         }))
        .ToList();

//<<<<<<< HEAD
    //public Task<TableroOperacionesViewModel> ObtenerTableroOperacionesAsync(DateTime? desde = null, DateTime? hasta = null)
   // {
       // throw new NotImplementedException();
//=======
    // Versión con periodo: los datos de prueba no dependen de fechas, solo se informa el periodo
    public async Task<TableroOperacionesViewModel> ObtenerTableroOperacionesAsync(DateTime? desde = null, DateTime? hasta = null)
    {
        var modelo = await ObtenerTableroOperacionesAsync();
        var hoy = HoraLocal.Ahora().Date;
        modelo.Desde = (desde ?? new DateTime(hoy.Year, hoy.Month, 1)).Date;
        modelo.Hasta = (hasta ?? modelo.Desde.AddMonths(1).AddDays(-1)).Date;
        return modelo;
//>>>>>>> e98582ffe67b3360e1433bed5bf9d536b46c464c
    }
}
