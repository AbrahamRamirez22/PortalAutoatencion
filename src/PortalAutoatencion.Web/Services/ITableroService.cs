// ============================================================
// ITableroService
// Contrato de los datos de los tableros.
// - Ahora: TableroServiceFake (datos de prueba)
// - Después: implementación real del backend
// Asíncrono (Task): el servidor no se queda bloqueado esperando
// a la base de datos y puede atender a otros usuarios mientras tanto.
// ============================================================

using PortalAutoatencion.Web.Models.Tablero;

namespace PortalAutoatencion.Web.Services;

public interface ITableroService
{
    // Tablero del cliente: SOLO datos de su empresa
    Task<TableroClienteViewModel> ObtenerTableroClienteAsync(int idCliente);

    // Tablero de usuarios internos: datos de todos los clientes
    //Task<TableroOperacionesViewModel> ObtenerTableroOperacionesAsync();
    // Tablero de usuarios internos: datos de todos los clientes, con periodo de medición
    Task<TableroOperacionesViewModel> ObtenerTableroOperacionesAsync(DateTime? desde = null, DateTime? hasta = null);

    // Tablero del Operador de Almacén: citas de hoy
    Task<TableroAlmacenViewModel> ObtenerTableroAlmacenAsync();
}
