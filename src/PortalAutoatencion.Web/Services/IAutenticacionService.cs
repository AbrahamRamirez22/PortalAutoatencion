// ============================================================
// IAutenticacionService
// Contrato del inicio de sesión.
// - Ahora: AutenticacionServiceFake (usuarios de prueba en memoria)
// - Después: implementación real del backend (SQL Server + hash)
// La pantalla no cambia al pasar de una a otra.
// ============================================================

using PortalAutoatencion.Web.Models;

namespace PortalAutoatencion.Web.Services;

public interface IAutenticacionService
{
    // Devuelve el usuario si las credenciales son correctas; null si no.
    UsuarioSesion? Validar(string nombreUsuario, string password);
}
