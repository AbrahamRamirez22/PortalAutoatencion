// ============================================================
// IDespachoService
// Contrato de la consulta de despachos.
// - Ahora: DespachoServiceFake (datos de prueba)
// - Después: implementación real del backend
// ============================================================

using PortalAutoatencion.Web.Models.Despachos;

namespace PortalAutoatencion.Web.Services;

public interface IDespachoService
{
    // Autorizaciones de retiro de UN cliente
    List<AutorizacionRetiroItem> ObtenerDespachos(int idCliente);

    // Detalle de un despacho. Devuelve null si no existe
    // o si NO pertenece a ese cliente.
    DespachoDetalleViewModel? ObtenerDetalle(int idCliente, int idAutorizacionRetiro);
}
