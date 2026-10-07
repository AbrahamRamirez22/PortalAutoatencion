// ============================================================
// DespachoServiceFake
// Despachos de prueba con su detalle y vehículo.
// Las fechas se calculan desde hoy.
// ============================================================

using PortalAutoatencion.Web.Models.Despachos;

namespace PortalAutoatencion.Web.Services.Fake;

public class DespachoServiceFake : IDespachoService
{
    private static DateTime Hoy => DateTime.Today;

    // Se usa para mostrar el número de la orden de ingreso de cada línea
    private readonly IIngresoService _ingresos;

    public DespachoServiceFake(IIngresoService ingresos)
    {
        _ingresos = ingresos;
    }

    // --- Datos de prueba: (IdCliente, detalle completo) ---
    // En cada línea, el número antes de la guía es el Id de la orden de ingreso.
    private static List<(int IdCliente, DespachoDetalleViewModel Despacho)> DatosBase() =>
    [
        Despacho(1, 192, 0, "PED-10458", null,
            Linea("TP-E14", "Laptop ThinkPad E14", "L-0402", 108, "T001", "004601", 40, 0),
            Linea("MN-27",  "Monitor 27\" IPS",     "L-0415", 107, "T001", "004602", 25, 0)),

        Despacho(1, 191, -1, "PED-10441", Vehiculo("B7K-482", "Luis Paredes Ríos", "Q45128793", -1, 9),
            Linea("TP-E14", "Laptop ThinkPad E14", "L-0402", 108, "T001", "004587", 30, 30)),

        Despacho(1, 188, -4, "PED-10397", Vehiculo("C2M-915", "Jorge Salazar Vega", "Q40871236", -4, 16),
            Linea("NT-205", "Neumáticos 205/55 R16", "L-0433", 106, "T001", "004529", 100, 100)),

        Despacho(1, 183, -9, "PED-10322", Vehiculo("A9T-330", "Carlos Huamán Quispe", "Q47720915", -9, 11),
            Linea("MN-27",  "Monitor 27\" IPS",       "L-0415", 107, "T001", "004470", 25, 25),
            Linea("TM-T20", "Impresora térmica TM-T20", "L-0521", 104, "T001", "004471", 10, 10)),

        Despacho(1, 176, -17, "PED-10251", Vehiculo("B7K-482", "Luis Paredes Ríos", "Q45128793", -17, 10),
            Linea("SL-OF01", "Silla de oficina ergonómica", null, 110, "T001", "004398", 90, 90)),

        Despacho(1, 169, -26, "PED-10174", Vehiculo("F3L-604", "Miguel Torres Lazo", "Q42339870", -26, 14),
            Linea("PS-450", "Paneles solares 450 W", "L-0507", 105, "T001", "004320", 60, 60),
            Linea("CB-CAT6", "Cable UTP Cat6 x 305 m", null, 103, "T001", "004321", 20, 20)),

        // Despacho de OTRO cliente: sirve para probar que no se puede ver
        Despacho(2, 190, -2, "PED-88812", Vehiculo("M1R-760", "Rosa Inga Paz", "Q41100422", -2, 8),
            Linea("FT-NPK", "Fertilizante NPK 50 kg", "L-0455", 201, "T002", "001144", 200, 200)),
    ];

    // Completa el número de orden de ingreso de cada línea
    private List<(int IdCliente, DespachoDetalleViewModel Despacho)> Datos()
    {
        var datos = DatosBase();
        foreach (var (idCliente, despacho) in datos)
        {
            foreach (var linea in despacho.Lineas)
            {
                linea.NumeroOrdenIngreso =
                    _ingresos.ObtenerDetalle(idCliente, linea.IdOrdenIngreso)?.Orden.NumeroOrden ?? "—";
            }
        }
        return datos;
    }

    // ------------------------------------------------------------
    // Lista de despachos del cliente (más recientes primero)
    // ------------------------------------------------------------
    public List<AutorizacionRetiroItem> ObtenerDespachos(int idCliente) =>
        Datos()
            .Where(d => d.IdCliente == idCliente)
            .Select(d => d.Despacho.Autorizacion)
            .OrderByDescending(a => a.FechaAutorizacion)
            .ToList();

    // ------------------------------------------------------------
    // Detalle: el filtro por cliente evita ver despachos ajenos
    // ------------------------------------------------------------
    public DespachoDetalleViewModel? ObtenerDetalle(int idCliente, int idAutorizacionRetiro) =>
        Datos()
            .Where(d => d.IdCliente == idCliente && d.Despacho.Autorizacion.IdAutorizacionRetiro == idAutorizacionRetiro)
            .Select(d => d.Despacho)
            .FirstOrDefault();

    // --- Ayudantes para armar los datos de prueba ---
    private static (int, DespachoDetalleViewModel) Despacho(
        int idCliente, int id, int diasAtras, string documento, VehiculoItem? vehiculo,
        params DetalleRetiroItem[] lineas)
    {
        var autorizacion = new AutorizacionRetiroItem
        {
            IdAutorizacionRetiro = id,
            Correlativo = 4000 + id,
            FechaAutorizacion = Hoy.AddDays(diasAtras).AddHours(8),
            NumDocumentoRef = documento,
            CantidadProductos = lineas.Length,
            TotalBultos = lineas.Sum(l => l.CantidadBultos),
            TieneConstancia = vehiculo is not null,
            DetalleTexto = string.Join(" ", lineas.Select(l => $"{l.Producto} {l.CodigoProducto} {l.Lote} {l.GuiaRemision}")),
        };

        return (idCliente, new DespachoDetalleViewModel
        {
            Autorizacion = autorizacion,
            Vehiculo = vehiculo,
            CorrelativoConstancia = vehiculo is null ? null : 7000 + id,
            FechaConstancia = vehiculo?.FechaSalida,
            Lineas = lineas.ToList(),
        });
    }

    private static VehiculoItem Vehiculo(string placa, string conductor, string licencia, int diasAtras, int hora) =>
        new()
        {
            Placa = placa,
            NombreConductor = conductor,
            Licencia = licencia,
            FechaIngreso = Hoy.AddDays(diasAtras).AddHours(hora),
            FechaSalida = Hoy.AddDays(diasAtras).AddHours(hora + 1),
        };

    private static DetalleRetiroItem Linea(string codigo, string producto, string? lote, int idOrdenIngreso,
                                           string serie, string numero, decimal bultos, decimal entregados) =>
        new()
        {
            CodigoProducto = codigo,
            Producto = producto,
            Lote = lote,
            IdOrdenIngreso = idOrdenIngreso,
            SerieGuia = serie,
            NumeroGuia = numero,
            CantidadBultos = bultos,
            BultosEntregados = entregados,
        };
}
