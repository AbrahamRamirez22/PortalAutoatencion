// ============================================================
// IIngresoService
// Contrato de la consulta de ingresos.
// - Ahora: IngresoServiceFake (datos de prueba)
// - Después: implementación real del backend
// Asíncrono (Task): el servidor no se queda bloqueado esperando
// a la base de datos y puede atender a otros usuarios mientras tanto.
// ============================================================

using PortalAutoatencion.Web.Models.Ingresos;

namespace PortalAutoatencion.Web.Services;

public interface IIngresoService
{
    // Órdenes de ingreso de UN cliente (el filtro lo aplica la consulta)
    Task<List<OrdenIngresoItem>> ObtenerOrdenesAsync(int idCliente, IngresosFiltro? filtro = null);

    // Detalle de una orden. Devuelve null si no existe
    // o si NO pertenece a ese cliente.
    Task<OrdenIngresoDetalleViewModel?> ObtenerDetalleAsync(int idCliente, int idOrdenIngreso);
}
