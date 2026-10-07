// ============================================================
// DespachosViewModel
// Datos de la consulta de despachos del cliente (EDT 3.3).
// Un despacho = una autorización de retiro con su detalle,
// la constancia de entrega y el vehículo que retiró
// (AutorizacionRetiros, DetAutorizacionRetiros,
//  ConstanciaEntregas, Vigilancias — Tabla 7).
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
    public string? Buscar { get; set; }    // N° de autorización, documento, producto o guía
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public string? Estado { get; set; }    // Entregado, Pendiente
}

// ------------------------------------------------------------
// Estados de un despacho
// ------------------------------------------------------------
public static class EstadoDespacho
{
    public const string Entregado = "Entregado";   // tiene constancia de entrega
    public const string Pendiente = "Pendiente";   // autorizado, aún no retirado
}

// ------------------------------------------------------------
// Cabecera: autorización de retiro
// ------------------------------------------------------------
public class AutorizacionRetiroItem
{
    public int IdAutorizacionRetiro { get; set; }
    public int Correlativo { get; set; }                 // AutorizacionRetiros.Correlativo
    public DateTime FechaAutorizacion { get; set; }
    public string NumDocumentoRef { get; set; } = "";   // documento del cliente que pidió el retiro
    public int CantidadProductos { get; set; }
    public decimal TotalBultos { get; set; }
    public bool TieneConstancia { get; set; }            // ¿ya se entregó?

    // Ej.: AR-2026-0187
    public string NumeroAutorizacion => $"AR-{FechaAutorizacion.Year}-{Correlativo:0000}";
    public string Estado => TieneConstancia ? EstadoDespacho.Entregado : EstadoDespacho.Pendiente;

    // Usado por la búsqueda: productos y guías del detalle
    public string DetalleTexto { get; set; } = "";
}

// ------------------------------------------------------------
// Pantalla de detalle
// ------------------------------------------------------------
public class DespachoDetalleViewModel
{
    public AutorizacionRetiroItem Autorizacion { get; set; } = new();
    public VehiculoItem? Vehiculo { get; set; }          // null si aún no se retiró

    // --- Constancia de entrega (ConstanciaEntregas) ---
    public int? CorrelativoConstancia { get; set; }
    public DateTime? FechaConstancia { get; set; }
    public string? NumeroConstancia => CorrelativoConstancia is null ? null : $"CE-{CorrelativoConstancia:0000}";
    public List<DetalleRetiroItem> Lineas { get; set; } = [];
}

// Vehículo y conductor que retiró la mercadería (Vigilancias)
public class VehiculoItem
{
    public string Placa { get; set; } = "";
    public string NombreConductor { get; set; } = "";
    public string Licencia { get; set; } = "";
    public DateTime FechaIngreso { get; set; }
    public DateTime? FechaSalida { get; set; }
}

// Producto autorizado a retirar (DetAutorizacionRetiros)
public class DetalleRetiroItem
{
    public string CodigoProducto { get; set; } = "";      // Productos.Codigo
    public string Producto { get; set; } = "";            // Productos.DescripcionProducto1
    public string? Lote { get; set; }
    public int IdOrdenIngreso { get; set; }                // de qué ingreso sale (vía IdDetOrdenIngreso)
    public string NumeroOrdenIngreso { get; set; } = "";  // Ej.: OI-2026-0402 (para mostrar)
    public string SerieGuia { get; set; } = "";
    public string NumeroGuia { get; set; } = "";
    public decimal CantidadBultos { get; set; }            // autorizados
    public decimal BultosEntregados { get; set; }          // según constancia

    public string GuiaRemision => $"{SerieGuia}-{NumeroGuia}";
}
