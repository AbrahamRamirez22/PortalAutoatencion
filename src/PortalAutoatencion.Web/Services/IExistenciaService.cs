// ============================================================
// IExistenciaService
// Contrato de la consulta de existencias.
// - Ahora: ExistenciaServiceFake (datos de prueba)
// - Después: implementación real del backend
// ============================================================

using PortalAutoatencion.Web.Models.Existencias;

namespace PortalAutoatencion.Web.Services;

public interface IExistenciaService
{
    // Existencias de UN cliente (segregación por depositante)
    List<ExistenciaItem> ObtenerExistencias(int idCliente);
}
