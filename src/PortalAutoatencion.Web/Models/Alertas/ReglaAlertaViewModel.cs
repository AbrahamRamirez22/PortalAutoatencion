// ============================================================
// ReglaAlertaViewModel
// Reglas de alerta de permanencia aduanera (OE3): cuántos días
// antes del vencimiento del régimen se avisa al cliente por correo.
// Tabla ReglaAlertaPermanencia. Una regla no se edita ni se borra
// (las alertas enviadas la referencian): se crea otra o se desactiva.
// ============================================================

namespace PortalAutoatencion.Web.Models.Alertas;

public class ReglaAlertaViewModel
{
    public List<ReglaAlertaItem> Reglas { get; set; } = [];

    // Días de las reglas activas, de mayor a menor (Ej.: 30 · 15 · 7)
    public List<int> DiasActivos =>
        Reglas.Where(r => r.Activo).Select(r => r.DiasAnticipacion).OrderDescending().ToList();
}

public class ReglaAlertaItem
{
    public int IdRegla { get; set; }
    public int DiasAnticipacion { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaRegistro { get; set; }
    public int AlertasEnviadas { get; set; }
}
