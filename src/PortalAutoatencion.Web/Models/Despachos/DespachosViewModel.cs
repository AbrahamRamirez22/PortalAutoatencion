// ============================================================
// DespachosViewModel
// Datos de la consulta de despachos del cliente (EDT 3.3).
// Un despacho = una autorización de retiro con su detalle y,
// cuando ya salió la mercadería, su constancia de entrega
// (AutorizacionRetiros, DetAutorizacionRetiros,
//  ConstanciaEntregas, DetConstanciaEntregas de la BD).
// ============================================================

namespace PortalAutoatencion.Web.Models.Despachos;

// ------------------------------------------------------------
// Pantalla de lista
// ------------------------------------------------------------
public class DespachosViewModel
{
    public DespachosFiltro Filtro { get; set; } = new();
    public List<AutorizacionRetiroItem> Items { get; set; } = [];

    public int TotalDespachos => Items.Count;
    public decimal TotalBultos => Items.Sum(i => i.TotalBultos);
}

// ------------------------------------------------------------
// Filtros (llegan por la URL)
// ------------------------------------------------------------
public class DespachosFiltro
{
    public string? Buscar { get; set; }    // N° de autorización, producto, lote o guía
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public string? Estado { get; set; }    // Entregado, Parcial, Pendiente
}

// ------------------------------------------------------------
// Estados de un despacho
// ------------------------------------------------------------
public static class EstadoDespacho
{
    public const string Entregado = "Entregado";        // constancia con todo lo autorizado
    public const string Parcial = "Entrega parcial";    // constancia con menos bultos que lo autorizado
    public const string Pendiente = "Pendiente de retiro"; // autorizado, aún sin constancia

    public static string ClaseCss(string estado) => estado switch
    {
        Entregado => "estado-en-plazo",
        Parcial => "tipo-aduanero",
        _ => "estado-por-vencer"
    };
}

// ------------------------------------------------------------
// Cabecera: autorización de retiro
// ------------------------------------------------------------
public class AutorizacionRetiroItem
{
    public int IdAutorizacionRetiro { get; set; }
    public string Correlativo { get; set; } = "";       // ya viene armado. Ej.: AR-2026-00051
    public DateTime FechaAutorizacion { get; set; }
    public int CantidadProductos { get; set; }
    public decimal TotalBultos { get; set; }             // autorizados
    public decimal TotalEntregados { get; set; }         // según constancia
    public bool TieneConstancia { get; set; }            // ¿ya salió la mercadería?

    public string NumeroAutorizacion => Correlativo;

    public string Estado =>
        !TieneConstancia ? EstadoDespacho.Pendiente
        : TotalEntregados < TotalBultos ? EstadoDespacho.Parcial
        : EstadoDespacho.Entregado;

    // Usado por la búsqueda: productos, lotes y guías del detalle
    public string DetalleTexto { get; set; } = "";
}

// ------------------------------------------------------------
// Pantalla de detalle
// ------------------------------------------------------------
public class DespachoDetalleViewModel
{
    public AutorizacionRetiroItem Autorizacion { get; set; } = new();

    // --- Constancia de entrega (null si aún no se retiró) ---
    public string? NumeroConstancia { get; set; }        // ConstanciaEntregas.Correlativo. Ej.: CE-2026-00051
    public DateTime? FechaConstancia { get; set; }

    public List<DetalleRetiroItem> Lineas { get; set; } = [];
}

// Producto autorizado a retirar (DetAutorizacionRetiros)
public class DetalleRetiroItem
{
    public string CodigoProducto { get; set; } = "";      // Productos.Codigo
    public string Producto { get; set; } = "";            // Productos.Descripcion
    public string? Lote { get; set; }
    public int IdOrdenIngreso { get; set; }                // de qué ingreso sale (vía IdDetOrdenIngreso)
    public string NumeroOrdenIngreso { get; set; } = "";  // Ej.: OI-2025-00101
    public string? SerieGuia { get; set; }
    public string? NumeroGuia { get; set; }
    public decimal CantidadBultos { get; set; }            // autorizados
    public decimal BultosEntregados { get; set; }          // según constancia
    public string UnidadBulto { get; set; } = "";

    public string GuiaRemision => SerieGuia is null ? "—" : $"{SerieGuia}-{NumeroGuia}";
}
