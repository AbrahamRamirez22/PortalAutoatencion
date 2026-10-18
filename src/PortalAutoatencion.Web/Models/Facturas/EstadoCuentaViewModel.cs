// ============================================================
// EstadoCuentaViewModel
// Estado de cuenta del cliente (EDT 3.6): resumen de lo
// facturado, cobrado y pendiente en una moneda, antigüedad del
// saldo y detalle de comprobantes.
// Se calcula con las facturas de IFacturaService (tabla Facturados):
// no necesita tablas ni servicios nuevos.
// ============================================================

namespace PortalAutoatencion.Web.Models.Facturas;

public class EstadoCuentaViewModel
{
    // --- Filtros ---
    public string Moneda { get; set; } = "PEN";          // un estado de cuenta por moneda
    public DateTime? Desde { get; set; }                 // por fecha de emisión
    public DateTime? Hasta { get; set; }
    public List<string> MonedasConMovimiento { get; set; } = [];

    // --- Encabezado ---
    public string NombreCliente { get; set; } = "";
    public DateTime FechaCorte { get; set; } = DateTime.Today;

    // --- Resumen ---
    public decimal TotalFacturado { get; set; }
    public decimal TotalCobrado { get; set; }
    public decimal SaldoPendiente => TotalFacturado - TotalCobrado;
    public decimal SaldoVencido { get; set; }

    // --- Antigüedad del saldo (cuánto debe y desde hace cuánto) ---
    public decimal PorVencer { get; set; }
    public decimal Vencido1a30 { get; set; }
    public decimal Vencido31a60 { get; set; }
    public decimal VencidoMas60 { get; set; }

    // --- Detalle ---
    public List<FacturaItem> Comprobantes { get; set; } = [];

    // Importe con el símbolo de la moneda elegida
    public string ConMoneda(decimal monto) => Moneda == "USD" ? $"US$ {monto:N2}" : $"S/ {monto:N2}";

    // Porcentaje de un tramo sobre el saldo (para la barra)
    public int Porcentaje(decimal monto) =>
        SaldoPendiente <= 0 ? 0 : (int)Math.Round(monto * 100 / SaldoPendiente);

    // Días de atraso de una factura con saldo (0 si aún no vence)
    public static int DiasVencida(FacturaItem f) =>
        f.Saldo > 0 && f.FechaVencimiento.Date < DateTime.Today ? (DateTime.Today - f.FechaVencimiento.Date).Days : 0;
}
