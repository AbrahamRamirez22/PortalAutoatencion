// ============================================================
// IUsuarioService
// Contrato de la administración de usuarios.
// - Ahora: UsuarioServiceFake (datos de prueba)
// - Después: UsuarioServiceSql (UsuarioPortal y Cliente)
// ============================================================

using PortalAutoatencion.Web.Models.Usuarios;

namespace PortalAutoatencion.Web.Services;

public interface IUsuarioService
{
    Task<List<UsuarioItem>> ObtenerUsuariosAsync(string? buscar, string? perfil);
    Task<int> ContarUsuariosAsync();
    Task<List<EmpresaItem>> ObtenerEmpresasAsync();          // clientes con portal activo
    Task<ResultadoOperacion> CrearAsync(NuevoUsuarioForm datos);
    Task<ResultadoOperacion> CambiarEstadoAsync(int idUsuarioPortal, bool activo);
    Task<ResultadoOperacion> DesbloquearAsync(int idUsuarioPortal);
}
