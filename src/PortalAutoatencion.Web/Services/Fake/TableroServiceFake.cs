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

    // ------------------------------------------------------------
    // Tablero del cliente
    // ------------------------------------------------------------
    public TableroClienteViewModel ObtenerTableroCliente(int idCliente)
    {
        var lotes = new List<LotePlazoItem>
        {
            new() { NumeroLote = "L-2026-0318", Producto = "Repuestos hidráulicos HX-200",  NumeroOrdenIngreso = "OI-2026-0318", FechaVencimientoRegimen = Hoy.AddDays(-3),  SaldoDisponible = 40 },
            new() { NumeroLote = "L-2026-0402", Producto = "Laptop ThinkPad E14",           NumeroOrdenIngreso = "OI-2026-0402", FechaVencimientoRegimen = Hoy.AddDays(6),   SaldoDisponible = 120 },
            new() { NumeroLote = "L-2026-0415", Producto = "Monitor 27\" IPS",               NumeroOrdenIngreso = "OI-2026-0415", FechaVencimientoRegimen = Hoy.AddDays(18),  SaldoDisponible = 75 },
            new() { NumeroLote = "L-2026-0433", Producto = "Neumáticos 205/55 R16",         NumeroOrdenIngreso = "OI-2026-0433", FechaVencimientoRegimen = Hoy.AddDays(27),  SaldoDisponible = 300 },
            new() { NumeroLote = "L-2026-0507", Producto = "Paneles solares 450 W",         NumeroOrdenIngreso = "OI-2026-0507", FechaVencimientoRegimen = Hoy.AddDays(64),  SaldoDisponible = 180 },
            new() { NumeroLote = "L-2026-0521", Producto = "Impresora térmica TM-T20",      NumeroOrdenIngreso = "OI-2026-0521", FechaVencimientoRegimen = Hoy.AddDays(132), SaldoDisponible = 60 },
        };

        return new TableroClienteViewModel
        {
            RazonSocial = "Importaciones Andinas S.A.C.",

            ProductosEnAlmacen = 24,
            UnidadesDisponibles = lotes.Sum(l => l.SaldoDisponible) + 1240,
            LotesPorVencer = lotes.Count(l => l.Estado == EstadoAduanero.PorVencer),
            SaldoPendiente = 8450.60m,

            // Los más urgentes primero
            LotesPlazo = lotes.OrderBy(l => l.DiasRestantes).ToList(),

            ProximasCitas =
            [
                new() { CodigoCita = "CT-01842", Fecha = Hoy.AddDays(1), HoraInicio = new(9, 0, 0),  TipoOperacion = "Despacho", PlacaVehiculo = "B7K-482", EstadoCita = "Aprobada" },
                new() { CodigoCita = "CT-01857", Fecha = Hoy.AddDays(3), HoraInicio = new(14, 30, 0), TipoOperacion = "Ingreso",  PlacaVehiculo = "C2M-915", EstadoCita = "Pendiente" },
            ],

            UltimosMovimientos =
            [
                new() { FechaHora = Hoy.AddHours(-15), TipoMovimiento = "Despacho", Producto = "Laptop ThinkPad E14",       NumeroLote = "L-2026-0402", Cantidad = 30,  GuiaRemision = "T001-004587" },
                new() { FechaHora = Hoy.AddDays(-2).AddHours(10), TipoMovimiento = "Ingreso",  Producto = "Impresora térmica TM-T20", NumeroLote = "L-2026-0521", Cantidad = 60,  GuiaRemision = "T001-004551" },
                new() { FechaHora = Hoy.AddDays(-4).AddHours(16), TipoMovimiento = "Despacho", Producto = "Neumáticos 205/55 R16",    NumeroLote = "L-2026-0433", Cantidad = 100, GuiaRemision = "T001-004529" },
                new() { FechaHora = Hoy.AddDays(-6).AddHours(9),  TipoMovimiento = "Ingreso",  Producto = "Paneles solares 450 W",    NumeroLote = "L-2026-0507", Cantidad = 180, GuiaRemision = "T001-004498" },
                new() { FechaHora = Hoy.AddDays(-9).AddHours(11), TipoMovimiento = "Despacho", Producto = "Monitor 27\" IPS",          NumeroLote = "L-2026-0415", Cantidad = 25,  GuiaRemision = "T001-004470" },
            ],
        };
    }

    // ------------------------------------------------------------
    // Tablero de operaciones (usuarios internos)
    // ------------------------------------------------------------
    public TableroOperacionesViewModel ObtenerTableroOperaciones()
    {
        var pendientes = new List<CitaItem>
        {
            new() { CodigoCita = "CT-01857", RazonSocial = "Importaciones Andinas S.A.C.", Fecha = Hoy.AddDays(3), HoraInicio = new(14, 30, 0), TipoOperacion = "Ingreso",  PlacaVehiculo = "C2M-915", EstadoCita = "Pendiente" },
            new() { CodigoCita = "CT-01859", RazonSocial = "Distribuidora del Pacífico S.A.", Fecha = Hoy.AddDays(1), HoraInicio = new(8, 0, 0),  TipoOperacion = "Despacho", PlacaVehiculo = "A4F-201", EstadoCita = "Pendiente" },
            new() { CodigoCita = "CT-01860", RazonSocial = "Tecnología Global E.I.R.L.",     Fecha = Hoy.AddDays(1), HoraInicio = new(10, 30, 0), TipoOperacion = "Despacho", PlacaVehiculo = "D9P-338", EstadoCita = "Pendiente" },
            new() { CodigoCita = "CT-01862", RazonSocial = "Agroexport Norte S.A.C.",       Fecha = Hoy.AddDays(2), HoraInicio = new(15, 0, 0),  TipoOperacion = "Ingreso",  PlacaVehiculo = "M1R-760", EstadoCita = "Pendiente" },
        };

        return new TableroOperacionesViewModel
        {
            // Valores de ejemplo; las metas son las del informe (Cap. 2.1)
            Indicadores =
            [
                new() { Codigo = "PCR", Nombre = "Reportes entregados en plazo",     Valor = 92, Meta = 100 },
                new() { Codigo = "PA",  Nombre = "Consultas resueltas por autoservicio", Valor = 48, Meta = 60 },
                new() { Codigo = "PCA", Nombre = "Lotes con plazo visible y alerta",  Valor = 100, Meta = 100 },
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
                new() { CodigoCita = "CT-01848", RazonSocial = "Agroexport Norte S.A.C.",         Fecha = Hoy, HoraInicio = new(8, 0, 0),   TipoOperacion = "Ingreso",  PlacaVehiculo = "M1R-702", EstadoCita = "Atendida" },
                new() { CodigoCita = "CT-01850", RazonSocial = "Importaciones Andinas S.A.C.",    Fecha = Hoy, HoraInicio = new(9, 30, 0),  TipoOperacion = "Despacho", PlacaVehiculo = "B7K-410", EstadoCita = "Atendida" },
                new() { CodigoCita = "CT-01851", RazonSocial = "Tecnología Global E.I.R.L.",      Fecha = Hoy, HoraInicio = new(11, 0, 0),  TipoOperacion = "Despacho", PlacaVehiculo = "D9P-221", EstadoCita = "Aprobada" },
                new() { CodigoCita = "CT-01853", RazonSocial = "Distribuidora del Pacífico S.A.", Fecha = Hoy, HoraInicio = new(14, 0, 0),  TipoOperacion = "Ingreso",  PlacaVehiculo = "A4F-198", EstadoCita = "Aprobada" },
                new() { CodigoCita = "CT-01855", RazonSocial = "Importaciones Andinas S.A.C.",    Fecha = Hoy, HoraInicio = new(16, 30, 0), TipoOperacion = "Ingreso",  PlacaVehiculo = "C2M-877", EstadoCita = "Aprobada" },
            ],
        };
    }
}
