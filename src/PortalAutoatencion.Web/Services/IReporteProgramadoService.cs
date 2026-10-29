// ============================================================
// IReporteProgramadoService
// Contrato de los reportes programados (Administrador).
// - Ahora: ReporteProgramadoServiceFake (datos de prueba)
// - Después: ReporteProgramadoServiceSql (ReporteProgramado y
//   EjecucionReporte). El envío real lo hace un proceso aparte.
// ============================================================

using PortalAutoatencion.Web.Models.Reportes;

namespace PortalAutoatencion.Web.Services;

public interface IReporteProgramadoService
{
    Task<List<ReporteItem>> ObtenerAsync(int? idCliente = null);
    Task<List<ClienteReporte>> ObtenerClientesAsync();
    Task<ResultadoOperacion> CrearAsync(NuevoReporteForm datos);
    Task<ResultadoOperacion> CambiarEstadoAsync(int idReporteProgramado, bool activo);   // pausar o reactivar
}
