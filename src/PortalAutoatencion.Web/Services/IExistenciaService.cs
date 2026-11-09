// ============================================================
// IExistenciaService
// Contrato de la consulta de existencias.
// - Ahora: ExistenciaServiceFake (datos de prueba)
// - Después: implementación real del backend
// Asíncrono (Task): el servidor no se queda bloqueado esperando
// a la base de datos y puede atender a otros usuarios mientras tanto.
// ============================================================

using PortalAutoatencion.Web.Models.Existencias;

namespace PortalAutoatencion.Web.Services;

public interface IExistenciaService
{
    // Existencias de UN cliente (segregación por depositante).
    // Con filtro: lo aplica la consulta (en SQL, el WHERE). Sin filtro: todas.
    Task<List<ExistenciaItem>> ObtenerExistenciasAsync(int idCliente, ExistenciasFiltro? filtro = null);
    Task<int> CantidadLotesPorvencerAsync(int diasUmbral = 30);
}
