// ============================================================
// IngresoServiceFake
// Órdenes de ingreso de prueba con su detalle.
// Las fechas se calculan desde hoy.
// ============================================================

using PortalAutoatencion.Web.Models.Ingresos;

namespace PortalAutoatencion.Web.Services.Fake;

public class IngresoServiceFake : IIngresoService
{
    private static DateTime Hoy => DateTime.Today;

    // --- Datos de prueba: (IdCliente, cabecera, detalle) ---
    private static List<(int IdCliente, OrdenIngresoItem Orden, List<DetalleIngresoItem> Lineas)> Datos() =>
    [
        Orden(1, 101, 640, -12,  false, "Iluminación LED",
            Linea("LD-18W", "Lámpara LED 18 W", "L-0640", Hoy.AddYears(3), 600),
            Linea("LD-09W", "Lámpara LED 9 W",  "L-0641", Hoy.AddYears(3), 300)),

        Orden(1, 102, 612, -45,  false, "Equipos de climatización",
            Linea("AC-12K", "Aire acondicionado 12 000 BTU", "L-0612", null, 48)),

        Orden(1, 103, 538, -180, true,  "Material de redes",
            Linea("CB-CAT6", "Cable UTP Cat6 x 305 m", null, null, 95),
            Linea("RJ-45",   "Conector RJ45 x 100 u", null, null, 40)),

        Orden(1, 104, 521, -233, true,  "Equipos de impresión",
            Linea("TM-T20", "Impresora térmica TM-T20", "L-0521", null, 60)),

        Orden(1, 105, 507, -301, true,  "Paneles fotovoltaicos",
            Linea("PS-450", "Paneles solares 450 W", "L-0507", null, 180)),

        Orden(1, 106, 433, -338, true,  "Neumáticos",
            Linea("NT-205", "Neumáticos 205/55 R16", "L-0433", Hoy.AddYears(4), 400)),

        Orden(1, 107, 415, -347, true,  "Monitores",
            Linea("MN-27", "Monitor 27\" IPS", "L-0415", null, 100)),

        Orden(1, 108, 402, -359, true,  "Equipos de cómputo",
            Linea("TP-E14", "Laptop ThinkPad E14", "L-0402", null, 150),
            Linea("TP-DCK", "Docking USB-C",       "L-0403", null, 80)),

        Orden(1, 109, 318, -368, true,  "Repuestos hidráulicos",
            Linea("HX-200", "Repuestos hidráulicos HX-200", "L-0318", null, 40)),

        Orden(1, 110, 290, -150, false, "Mobiliario de oficina",
            Linea("SL-OF01", "Silla de oficina ergonómica", null, null, 300)),

        // Orden de OTRO cliente: sirve para probar que no se puede ver
        Orden(2, 201, 455, -20,  true,  "Fertilizantes",
            Linea("FT-NPK", "Fertilizante NPK 50 kg", "L-0455", Hoy.AddMonths(18), 500)),
    ];

    // ------------------------------------------------------------
    // Lista de órdenes del cliente (más recientes primero)
    // ------------------------------------------------------------
    public List<OrdenIngresoItem> ObtenerOrdenes(int idCliente) =>
        Datos()
            .Where(d => d.IdCliente == idCliente)
            .Select(d => d.Orden)
            .OrderByDescending(o => o.FechaIngreso)
            .ToList();

    // ------------------------------------------------------------
    // Detalle: el filtro por cliente evita ver órdenes ajenas
    // ------------------------------------------------------------
    public OrdenIngresoDetalleViewModel? ObtenerDetalle(int idCliente, int idOrdenIngreso)
    {
        var dato = Datos().FirstOrDefault(d =>
            d.IdCliente == idCliente && d.Orden.IdOrdenIngreso == idOrdenIngreso);

        return dato.Orden is null
            ? null
            : new OrdenIngresoDetalleViewModel { Orden = dato.Orden, Lineas = dato.Lineas, Guias = Guias(dato.Orden) };
    }

    // --- Ayudantes para armar los datos de prueba ---
    private static (int, OrdenIngresoItem, List<DetalleIngresoItem>) Orden(
        int idCliente, int id, int correlativo, int diasAtras, bool aduanero, string descripcion,
        params DetalleIngresoItem[] lineas)
    {
        var fecha = Hoy.AddDays(diasAtras);
        var orden = new OrdenIngresoItem
        {
            IdOrdenIngreso = id,
            Anio = fecha.Year,
            Correlativo = correlativo,
            FechaIngreso = fecha.AddHours(9),
            EsAduanero = aduanero,
            // Prueba: depósito aduanero = 12 meses desde el ingreso.
            // En la versión real esta fecha viene ya calculada del ERP.
            FechaVencimientoRegimen = aduanero ? fecha.Date.AddDays(365) : null,
            DescripcionMercaderia = descripcion,
            CantidadProductos = lineas.Length,
            TotalBultos = lineas.Sum(l => l.CantidadBultos),
            ProductosTexto = string.Join(" ", lineas.Select(l => $"{l.Producto} {l.CodigoProducto} {l.Lote}")),
        };
        return (idCliente, orden, lineas.ToList());
    }

    private static DetalleIngresoItem Linea(string codigo, string producto, string? lote, DateTime? vence, decimal bultos) =>
        new()
        {
            CodigoProducto = codigo,
            Producto = producto,
            Lote = lote,
            FechaVencimiento = vence,
            CantidadBultos = bultos,
            UnidadBulto = Unidades.GetValueOrDefault(codigo, "Bultos"),
        };

    // Unidad de cada producto de prueba (Productos.IdUnidadBulto → UnidadBulto)
    private static readonly Dictionary<string, string> Unidades = new()
    {
        ["CB-CAT6"] = "Rollos",
        ["PS-450"]  = "Pallets",
        ["NT-205"]  = "Unidades",
        ["FT-NPK"]  = "Sacos",
    };

    // Guía de remisión de prueba: una por orden; algunas con bultos dañados
    private static List<GuiaIngresoItem> Guias(OrdenIngresoItem orden)
    {
        var malos = orden.Correlativo switch { 433 => 3m, 402 => 2m, _ => 0m };
        return
        [
            new()
            {
                SerieGuia = "EG01",
                NumGuia = (100000 + orden.Correlativo).ToString(),
                FechaEmision = orden.FechaIngreso.Date.AddDays(-1),
                CantidadBultos = orden.TotalBultos,
                CantidadBuenos = orden.TotalBultos - malos,
                CantidadMalos = malos,
            },
        ];
    }
}
