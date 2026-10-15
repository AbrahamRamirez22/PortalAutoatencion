// ============================================================
// FacturasViewModel
// Datos de la consulta de facturas del cliente (EDT 3.5).
// Una fila = un comprobante de la tabla Facturados de la BD.
// El PDF no se guarda en la BD: se pide a Nubefact con la
// serie y el número del comprobante.
// ============================================================

namespace PortalAutoatencion.Web.Models.Facturas;

// ------------------------------------------------------------
// Pantalla de lista
// ------------------------------------------------------------
public class FacturasViewModel
{
    public FacturasFiltro Filtro { get; set; } = new();
    public List<FacturaItem> Items { get; set; } = [];

    // --- Resumen (sobre todas las facturas, sin filtrar) ---
    public decimal SaldoPen { get; set; }
    public decimal SaldoUsd { get; set; }
    public int FacturasVencidas { get; set; }
    public int FacturasPendientes { get; set; }
}

// ------------------------------------------------------------
// Filtros (llegan por la URL)
// ------------------------------------------------------------
public class FacturasFiltro
{
    public string? Buscar { get; set; }    // serie y número. Ej.: F001-00015890
    public DateTime? Desde { get; set; }   // por fecha de emisión
    public DateTime? Hasta { get; set; }
    public string? Estado { get; set; }    // Pagada, Pendiente, Vencida
    public string? Moneda { get; set; }    // PEN, USD
}

// ------------------------------------------------------------
// Estados de una factura (se calculan, no se guardan)
// ------------------------------------------------------------
public static class EstadoFactura
{
    public const string Pagada = "Pagada";        // saldo en cero
    public const string Pendiente = "Pendiente";  // con saldo y aún no vence
    public const string Vencida = "Vencida";      // con saldo y ya pasó su vencimiento

    public static string ClaseCss(string estado) => estado switch
    {
        Pagada => "estado-en-plazo",
        Vencida => "estado-vencido",
        _ => "estado-por-vencer"
    };
}

// ------------------------------------------------------------
// Una factura (Facturados)
// ------------------------------------------------------------
public class FacturaItem
{
    public int IdFacturado { get; set; }
    public string SerieDoc { get; set; } = "";
    public string NumDoc { get; set; } = "";
    public DateTime FechaEmision { get; set; }
    public DateTime FechaVencimiento { get; set; }
    public string Moneda { get; set; } = "";       // PEN o USD
    public decimal Gravado { get; set; }
    public decimal MontoIgv { get; set; }
    public decimal Total { get; set; }
    public decimal Cobrado { get; set; }
    public decimal Saldo { get; set; }

    // Ej.: F001-00015890
    public string NumeroComprobante => $"{SerieDoc}-{NumDoc}";

    public string Estado =>
        Saldo <= 0 ? EstadoFactura.Pagada
        : FechaVencimiento.Date < DateTime.Today ? EstadoFactura.Vencida
        : EstadoFactura.Pendiente;

    // Importe con su símbolo: S/ 4,956.00 o US$ 1,624.00
    public string ConMoneda(decimal monto) =>
        Moneda == "USD" ? $"US$ {monto:N2}" : $"S/ {monto:N2}";
}
