// ============================================================
// IReglaAlertaService
// Contrato de las reglas de alerta de permanencia.
// - Ahora: ReglaAlertaServiceFake (datos de prueba)
// - Después: ReglaAlertaServiceSql (ReglaAlertaPermanencia)
// ============================================================

using PortalAutoatencion.Web.Models.Alertas;

namespace PortalAutoatencion.Web.Services;

public interface IReglaAlertaService
{
    Task<List<ReglaAlertaItem>> ObtenerReglasAsync();
    Task<ResultadoOperacion> CrearReglaAsync(int diasAnticipacion);
    Task<ResultadoOperacion> CambiarEstadoAsync(int idRegla, bool activo);   // activar o desactivar
}
