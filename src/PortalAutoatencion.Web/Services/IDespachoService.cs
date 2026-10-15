// ============================================================
// IDespachoService
// Contrato de la consulta de despachos.
// - Ahora: DespachoServiceFake (datos de prueba)
// - Después: implementación real del backend
// Asíncrono (Task): el servidor no se queda bloqueado esperando
// a la base de datos y puede atender a otros usuarios mientras tanto.
// ============================================================

using PortalAutoatencion.Web.Models.Despachos;

namespace PortalAutoatencion.Web.Services;

public interface IDespachoService
{
    // Autorizaciones de retiro de UN cliente (el filtro lo aplica la consulta)
    Task<List<AutorizacionRetiroItem>> ObtenerDespachosAsync(int idCliente, DespachosFiltro? filtro = null);

    // Detalle de un despacho. Devuelve null si no existe
    // o si NO pertenece a ese cliente.
    Task<DespachoDetalleViewModel?> ObtenerDetalleAsync(int idCliente, int idAutorizacionRetiro);
}
