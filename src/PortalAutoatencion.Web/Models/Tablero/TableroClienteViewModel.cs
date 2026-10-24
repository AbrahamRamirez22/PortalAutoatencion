// ============================================================
// TableroClienteViewModel
// Datos del tablero que ve el Cliente Depositante al ingresar.
// Sus números salen de las mismas fuentes que Existencias,
// Ingresos y Despachos, así que siempre cuadran entre pantallas.
// ============================================================

using PortalAutoatencion.Web.Models.Existencias;

namespace PortalAutoatencion.Web.Models.Tablero;

public class TableroClienteViewModel
{
    public string NombreCliente { get; set; } = "";        // Clientes.NombreCliente

    // --- Tarjetas de resumen ---
    public int ProductosEnAlmacen { get; set; }
    public decimal BultosEnAlmacen { get; set; }
    public int OrdenesPorVencer { get; set; }             // por orden de ingreso, igual que Existencias
    public decimal SaldoPendientePen { get; set; }        // Facturados.Saldo en soles
    public decimal SaldoPendienteUsd { get; set; }        // Facturados.Saldo en dólares

    // --- Listas ---
    public List<OrdenExistencia> OrdenesPlazo { get; set; } = [];   // solo depósito aduanero, por orden
    public List<CitaItem> ProximasCitas { get; set; } = [];
    public List<MovimientoItem> UltimosMovimientos { get; set; } = [];
}

// ------------------------------------------------------------
// Movimiento de ingreso o despacho
// ------------------------------------------------------------
public class MovimientoItem
{
    public DateTime FechaHora { get; set; }
    public string TipoMovimiento { get; set; } = ""; // Ingreso / Despacho
    public string Producto { get; set; } = "";
    public string? Lote { get; set; }
    public decimal Cantidad { get; set; }            // bultos
    public string Documento { get; set; } = "";      // N° de orden (ingreso) o de constancia (despacho)
}

// ------------------------------------------------------------
// Cita de atención en muelle (Cita + FranjaHoraria de la BD)
// Estados: Pendiente, Aprobada, Rechazada, Atendida, Cancelada, NoAsistio
// ------------------------------------------------------------
public class CitaItem
{
    public int IdCita { get; set; }
    public string Codigo { get; set; } = "";
    public string? NombreCliente { get; set; } // solo se muestra a usuarios internos
    public DateTime Fecha { get; set; }
    public TimeSpan HoraInicio { get; set; }
    public string TipoOperacion { get; set; } = ""; // Ingreso / Despacho
    public string PlacaVehiculo { get; set; } = "";
    public string Estado { get; set; } = "";

    // Conductor (lo necesita el operador en garita)
    public string NombreConductor { get; set; } = "";
    public string LicenciaConductor { get; set; } = "";
}
