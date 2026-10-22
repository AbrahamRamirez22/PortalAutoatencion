// ============================================================
// IConsultaTradicionalService
// Contrato del registro de consultas tradicionales.
// - Ahora: ConsultaTradicionalServiceFake (datos de prueba)
// - Después: ConsultaTradicionalServiceSql (SolicitudConsultaTradicional)
// Los filtros se aplican en el servicio (en SQL serán el WHERE).
// ============================================================

using PortalAutoatencion.Web.Models.Consultas;

namespace PortalAutoatencion.Web.Services;

public interface IConsultaTradicionalService
{
    Task<List<ConsultaItem>> ObtenerAsync(FiltroConsultas filtro);
    Task<List<ClienteConsulta>> ObtenerClientesAsync();
    Task<ResultadoOperacion> RegistrarAsync(NuevaConsultaForm datos, int idUsuarioRegistro);
}
