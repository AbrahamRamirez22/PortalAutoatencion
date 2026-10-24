// ============================================================
// TableroOperacionesViewModel
// Datos del tablero de los usuarios internos
// (Administrador de Operaciones y Operador de Almacén).
// ============================================================

namespace PortalAutoatencion.Web.Models.Tablero;

public class TableroOperacionesViewModel
{
    // --- Indicadores de los objetivos específicos (OE1 a OE4) ---
    public List<IndicadorItem> Indicadores { get; set; } = [];

    // --- Contadores ---
    public int ClientesActivos { get; set; }
    public int CitasPorAprobar { get; set; }
    public int LotesPorVencer { get; set; }   // cuenta órdenes de ingreso por vencer (mismo criterio que Existencias)

    // --- Citas pendientes de aprobación ---
    public List<CitaItem> CitasPendientes { get; set; } = [];
}

// ------------------------------------------------------------
// Indicador con su valor actual y su meta
// ------------------------------------------------------------
public class IndicadorItem
{
    public string Codigo { get; set; } = "";      // PCR, PA, PCA, PCL
    public string Nombre { get; set; } = "";
    public decimal Valor { get; set; }             // porcentaje actual
    public decimal Meta { get; set; }              // porcentaje meta

    public bool CumpleMeta => Valor >= Meta;
}
