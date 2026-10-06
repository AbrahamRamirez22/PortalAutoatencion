// ============================================================
// TableroClienteViewModel
// Datos del tablero que ve el Cliente Depositante al ingresar.
// ============================================================

namespace PortalAutoatencion.Web.Models.Tablero;

public class TableroClienteViewModel
{
    public string RazonSocial { get; set; } = "";

    // --- Tarjetas de resumen ---
    public int ProductosEnAlmacen { get; set; }
    public decimal UnidadesDisponibles { get; set; }
    public int LotesPorVencer { get; set; }
    public decimal SaldoPendiente { get; set; }

    // --- Listas ---
    public List<LotePlazoItem> LotesPlazo { get; set; } = [];
    public List<CitaItem> ProximasCitas { get; set; } = [];
    public List<MovimientoItem> UltimosMovimientos { get; set; } = [];
}

// ------------------------------------------------------------
// Lote con su plazo de permanencia aduanera
// ------------------------------------------------------------
public class LotePlazoItem
{
    public string NumeroLote { get; set; } = "";
    public string Producto { get; set; } = "";
    public string NumeroOrdenIngreso { get; set; } = "";
    public DateTime FechaVencimientoRegimen { get; set; }
    public decimal SaldoDisponible { get; set; }

    // Calculados: días que faltan y estado
    public int DiasRestantes => (FechaVencimientoRegimen.Date - DateTime.Today).Days;
    public string Estado => EstadoAduanero.SegunDias(DiasRestantes);
}

// ------------------------------------------------------------
// Movimiento de ingreso o despacho
// ------------------------------------------------------------
public class MovimientoItem
{
    public DateTime FechaHora { get; set; }
    public string TipoMovimiento { get; set; } = ""; // Ingreso / Despacho
    public string Producto { get; set; } = "";
    public string NumeroLote { get; set; } = "";
    public decimal Cantidad { get; set; }
    public string GuiaRemision { get; set; } = "";
}

// ------------------------------------------------------------
// Cita de atención en muelle
// ------------------------------------------------------------
public class CitaItem
{
    public string CodigoCita { get; set; } = "";
    public string? RazonSocial { get; set; } // solo se muestra a usuarios internos
    public DateTime Fecha { get; set; }
    public TimeSpan HoraInicio { get; set; }
    public string TipoOperacion { get; set; } = ""; // Ingreso / Despacho
    public string PlacaVehiculo { get; set; } = "";
    public string EstadoCita { get; set; } = "";
}
