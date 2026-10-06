// ============================================================
// ITableroService
// Contrato de los datos de los tableros.
// - Ahora: TableroServiceFake (datos de prueba)
// - Después: implementación real del backend
// ============================================================

using PortalAutoatencion.Web.Models.Tablero;

namespace PortalAutoatencion.Web.Services;

public interface ITableroService
{
    // Tablero del cliente: SOLO datos de su empresa
    TableroClienteViewModel ObtenerTableroCliente(int idCliente);

    // Tablero de usuarios internos: datos de todos los clientes
    TableroOperacionesViewModel ObtenerTableroOperaciones();

    // Tablero del Operador de Almacén: citas de hoy
    TableroAlmacenViewModel ObtenerTableroAlmacen();
}
