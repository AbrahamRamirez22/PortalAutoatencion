// ============================================================
// TableroServiceFake
// Datos de prueba para los tableros.
// Las fechas se calculan desde hoy para que siempre se vean actuales.
// ============================================================

using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Tablero;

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
    public TableroClienteViewModel ObtenerTableroCliente(int idCliente)
    {
        var existencias = _existencias.ObtenerExistencias(idCliente);

        // Últimos movimientos: líneas de ingreso + líneas entregadas
        var ingresos = _ingresos.ObtenerOrdenes(idCliente)
            .SelectMany(o => _ingresos.ObtenerDetalle(idCliente, o.IdOrdenIngreso)!.Lineas
                .Select(l => new MovimientoItem
                {
                    FechaHora = o.FechaIngreso,
                    TipoMovimiento = "Ingreso",
                    Producto = l.Producto,
                    Lote = l.Lote,
                    Cantidad = l.CantidadBultos,
                    Documento = o.NumeroOrden,
                }));

        var despachos = _despachos.ObtenerDespachos(idCliente)
            .Where(d => d.TieneConstancia)
            .Select(d => _despachos.ObtenerDetalle(idCliente, d.IdAutorizacionRetiro)!)
            .SelectMany(d => d.Lineas.Select(l => new MovimientoItem
            {
                FechaHora = d.Vehiculo!.FechaSalida ?? d.Autorizacion.FechaAutorizacion,
                TipoMovimiento = "Despacho",
                Producto = l.Producto,
                Lote = l.Lote,
                Cantidad = l.BultosEntregados,
                Documento = l.GuiaRemision,
            }));

        return new TableroClienteViewModel
        {
            NombreCliente = "Importaciones Andinas S.A.C.",

            ProductosEnAlmacen = existencias.Count,
            BultosEnAlmacen = existencias.Sum(e => e.SaldoBultos),
            LotesPorVencer = existencias.Count(e => e.Estado == EstadoAduanero.PorVencer),
            SaldoPendiente = 8450.60m, // se calculará desde Facturados (módulo 3.6)

            // Solo mercadería en depósito aduanero, la más urgente primero
            LotesPlazo = existencias
                .Where(e => e.EsAduanero)
                .OrderBy(e => e.DiasRestantes)
                .Take(6)
                .ToList(),

            ProximasCitas =
            [
                new() { Codigo = "CT-01842", Fecha = Hoy.AddDays(1), HoraInicio = new(9, 0, 0),   TipoOperacion = "Despacho", PlacaVehiculo = "B7K-482", Estado = "Aprobada" },
                new() { Codigo = "CT-01857", Fecha = Hoy.AddDays(3), HoraInicio = new(14, 30, 0), TipoOperacion = "Ingreso",  PlacaVehiculo = "C2M-915", Estado = "Pendiente" },
            ],

            UltimosMovimientos = ingresos.Concat(despachos)
                .OrderByDescending(m => m.FechaHora)
                .Take(6)
                .ToList(),
        };
    }

    // ------------------------------------------------------------
    // Tablero de operaciones (usuarios internos)
    // ------------------------------------------------------------
    public TableroOperacionesViewModel ObtenerTableroOperaciones()
    {
        var pendientes = new List<CitaItem>
        {
            new() { Codigo = "CT-01857", NombreCliente = "Importaciones Andinas S.A.C.", Fecha = Hoy.AddDays(3), HoraInicio = new(14, 30, 0), TipoOperacion = "Ingreso",  PlacaVehiculo = "C2M-915", Estado = "Pendiente" },
            new() { Codigo = "CT-01859", NombreCliente = "Distribuidora del Pacífico S.A.", Fecha = Hoy.AddDays(1), HoraInicio = new(8, 0, 0),  TipoOperacion = "Despacho", PlacaVehiculo = "A4F-201", Estado = "Pendiente" },
            new() { Codigo = "CT-01860", NombreCliente = "Tecnología Global E.I.R.L.",     Fecha = Hoy.AddDays(1), HoraInicio = new(10, 30, 0), TipoOperacion = "Despacho", PlacaVehiculo = "D9P-338", Estado = "Pendiente" },
            new() { Codigo = "CT-01862", NombreCliente = "Agroexport Norte S.A.C.",       Fecha = Hoy.AddDays(2), HoraInicio = new(15, 0, 0),  TipoOperacion = "Ingreso",  PlacaVehiculo = "M1R-760", Estado = "Pendiente" },
        };

        return new TableroOperacionesViewModel
        {
            // Valores de ejemplo; nombres y metas según los OE rev02 (Cap. 2.1)
            Indicadores =
            [
                new() { Codigo = "PCR", Nombre = "Reportes periódicos enviados en plazo",     Valor = 92, Meta = 100 },
                new() { Codigo = "PA",  Nombre = "Consultas resueltas en el portal", Valor = 48, Meta = 60 },
                new() { Codigo = "PCA", Nombre = "Ingresos aduaneros con alerta emitida",  Valor = 100, Meta = 100 },
                new() { Codigo = "PCL", Nombre = "Citas solicitadas por el portal",   Valor = 63, Meta = 70 },
            ],

            ClientesActivos = 32,
            CitasPorAprobar = pendientes.Count,
            LotesPorVencer = 14,

            CitasPendientes = pendientes.OrderBy(c => c.Fecha).ThenBy(c => c.HoraInicio).ToList(),
        };
    }

    // ------------------------------------------------------------
    // Tablero del Operador de Almacén (citas de hoy)
    // ------------------------------------------------------------
    public TableroAlmacenViewModel ObtenerTableroAlmacen()
    {
        return new TableroAlmacenViewModel
        {
            CitasHoy =
            [
                new() { Codigo = "CT-01848", NombreCliente = "Agroexport Norte S.A.C.",         Fecha = Hoy, HoraInicio = new(8, 0, 0),   TipoOperacion = "Ingreso",  PlacaVehiculo = "M1R-702", Estado = "Atendida" },
                new() { Codigo = "CT-01850", NombreCliente = "Importaciones Andinas S.A.C.",    Fecha = Hoy, HoraInicio = new(9, 30, 0),  TipoOperacion = "Despacho", PlacaVehiculo = "B7K-410", Estado = "Atendida" },
                new() { Codigo = "CT-01851", NombreCliente = "Tecnología Global E.I.R.L.",      Fecha = Hoy, HoraInicio = new(11, 0, 0),  TipoOperacion = "Despacho", PlacaVehiculo = "D9P-221", Estado = "Aprobada" },
                new() { Codigo = "CT-01853", NombreCliente = "Distribuidora del Pacífico S.A.", Fecha = Hoy, HoraInicio = new(14, 0, 0),  TipoOperacion = "Ingreso",  PlacaVehiculo = "A4F-198", Estado = "Aprobada" },
                new() { Codigo = "CT-01855", NombreCliente = "Importaciones Andinas S.A.C.",    Fecha = Hoy, HoraInicio = new(16, 30, 0), TipoOperacion = "Ingreso",  PlacaVehiculo = "C2M-877", Estado = "Aprobada" },
            ],
        };
    }
}
