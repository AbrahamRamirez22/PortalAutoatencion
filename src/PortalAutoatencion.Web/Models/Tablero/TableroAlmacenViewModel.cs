// ============================================================
// TableroAlmacenViewModel
// Tablero del Operador de Almacén: las citas del día que
// debe atender en el muelle.
// ============================================================

namespace PortalAutoatencion.Web.Models.Tablero;

public class TableroAlmacenViewModel
{
    public List<CitaItem> CitasHoy { get; set; } = [];

    // --- Contadores (calculados desde la lista) ---
    public int TotalHoy => CitasHoy.Count;
    public int PorAtender => CitasHoy.Count(c => c.EstadoCita == "Aprobada");
    public int Atendidas => CitasHoy.Count(c => c.EstadoCita == "Atendida");
}
