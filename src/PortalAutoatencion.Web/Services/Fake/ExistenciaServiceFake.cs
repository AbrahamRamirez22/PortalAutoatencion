// ============================================================
// ExistenciaServiceFake
// Existencias de prueba. Las fechas se calculan desde hoy.
// ============================================================

using PortalAutoatencion.Web.Models.Existencias;

namespace PortalAutoatencion.Web.Services.Fake;

public class ExistenciaServiceFake : IExistenciaService
{
    private static DateTime Hoy => DateTime.Today;

    public List<ExistenciaItem> ObtenerExistencias(int idCliente)
    {
        return
        [
            // --- Depósito aduanero ---
            new() { CodigoProducto = "HX-200",  Producto = "Repuestos hidráulicos HX-200", NumeroLote = "L-2026-0318", NumeroOrdenIngreso = "OI-2026-0318", FechaIngreso = Hoy.AddDays(-362), Saldo = 40,  UnidadMedida = "Bultos", EsAduanero = true, FechaVencimientoAduanero = Hoy.AddDays(-3) },
            new() { CodigoProducto = "TP-E14",  Producto = "Laptop ThinkPad E14",          NumeroLote = "L-2026-0402", NumeroOrdenIngreso = "OI-2026-0402", FechaIngreso = Hoy.AddDays(-359), Saldo = 120, UnidadMedida = "Cajas",  EsAduanero = true, FechaVencimientoAduanero = Hoy.AddDays(6) },
            new() { CodigoProducto = "MN-27",   Producto = "Monitor 27\" IPS",              NumeroLote = "L-2026-0415", NumeroOrdenIngreso = "OI-2026-0415", FechaIngreso = Hoy.AddDays(-347), Saldo = 75,  UnidadMedida = "Cajas",  EsAduanero = true, FechaVencimientoAduanero = Hoy.AddDays(18) },
            new() { CodigoProducto = "NT-205",  Producto = "Neumáticos 205/55 R16",        NumeroLote = "L-2026-0433", NumeroOrdenIngreso = "OI-2026-0433", FechaIngreso = Hoy.AddDays(-338), Saldo = 300, UnidadMedida = "Unidades", EsAduanero = true, FechaVencimientoAduanero = Hoy.AddDays(27) },
            new() { CodigoProducto = "PS-450",  Producto = "Paneles solares 450 W",        NumeroLote = "L-2026-0507", NumeroOrdenIngreso = "OI-2026-0507", FechaIngreso = Hoy.AddDays(-301), Saldo = 180, UnidadMedida = "Unidades", EsAduanero = true, FechaVencimientoAduanero = Hoy.AddDays(64) },
            new() { CodigoProducto = "TM-T20",  Producto = "Impresora térmica TM-T20",     NumeroLote = "L-2026-0521", NumeroOrdenIngreso = "OI-2026-0521", FechaIngreso = Hoy.AddDays(-233), Saldo = 60,  UnidadMedida = "Cajas",  EsAduanero = true, FechaVencimientoAduanero = Hoy.AddDays(132) },
            new() { CodigoProducto = "CB-CAT6", Producto = "Cable UTP Cat6 x 305 m",       NumeroLote = null,          NumeroOrdenIngreso = "OI-2026-0538", FechaIngreso = Hoy.AddDays(-180), Saldo = 95,  UnidadMedida = "Rollos", EsAduanero = true, FechaVencimientoAduanero = Hoy.AddDays(185) },

            // --- Nacionalizada (sin plazo aduanero) ---
            new() { CodigoProducto = "SL-OF01", Producto = "Silla de oficina ergonómica",  NumeroLote = null,          NumeroOrdenIngreso = "OI-2026-0290", FechaIngreso = Hoy.AddDays(-120), Saldo = 210, UnidadMedida = "Cajas",  EsAduanero = false },
            new() { CodigoProducto = "AC-12K",  Producto = "Aire acondicionado 12 000 BTU", NumeroLote = "L-2026-0612", NumeroOrdenIngreso = "OI-2026-0612", FechaIngreso = Hoy.AddDays(-45), Saldo = 48,  UnidadMedida = "Cajas",  EsAduanero = false },
            new() { CodigoProducto = "LD-18W",  Producto = "Lámpara LED 18 W",             NumeroLote = "L-2026-0640", NumeroOrdenIngreso = "OI-2026-0640", FechaIngreso = Hoy.AddDays(-12), Saldo = 900, UnidadMedida = "Unidades", EsAduanero = false },
        ];
    }
}
