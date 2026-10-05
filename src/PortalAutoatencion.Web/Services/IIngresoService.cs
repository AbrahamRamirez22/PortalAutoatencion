// ============================================================
// IIngresoService
// Contrato de la consulta de ingresos.
// - Ahora: IngresoServiceFake (datos de prueba)
// - Después: implementación real del backend
// ============================================================

using PortalAutoatencion.Web.Models.Ingresos;

namespace PortalAutoatencion.Web.Services;

public interface IIngresoService
{
    // Órdenes de ingreso de UN cliente
    List<OrdenIngresoItem> ObtenerOrdenes(int idCliente);

    // Detalle de una orden. Devuelve null si no existe
    // o si NO pertenece a ese cliente.
    OrdenIngresoDetalleViewModel? ObtenerDetalle(int idCliente, int idOrdenIngreso);
}
