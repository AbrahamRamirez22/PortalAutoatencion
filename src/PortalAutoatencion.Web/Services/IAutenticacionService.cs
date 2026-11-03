// ============================================================
// IAutenticacionService
// Contrato del inicio de sesión.
// - Ahora: AutenticacionServiceFake (usuarios de prueba en memoria)
// - Después: implementación real del backend (SQL Server + hash)
// La pantalla no cambia al pasar de una a otra.
// Asíncrono (Task): el servidor no se queda bloqueado esperando
// a la base de datos y puede atender a otros usuarios mientras tanto.
// ============================================================

using PortalAutoatencion.Web.Models;

namespace PortalAutoatencion.Web.Services;

public interface IAutenticacionService
{
    // Revisa las credenciales y dice si puede entrar (y si no, por qué).
    Task<ResultadoLogin> ValidarAsync(string correo, string password);

    // Guarda la contraseña que el usuario crea al entrar con una temporal
    // (y apaga RequiereCambioPassword). Devuelve false si el usuario ya no existe o está inactivo.
    Task<bool> CambiarPasswordAsync(int idUsuarioPortal, string nuevaPassword);
}

// ------------------------------------------------------------
// Resultado del intento de inicio de sesión
// ------------------------------------------------------------
public enum EstadoLogin
{
    Exitoso,
    Incorrecto,     // correo o contraseña mal (no se dice cuál)
    Bloqueado,      // demasiados intentos fallidos (UsuarioPortal.BloqueadoHasta)
    Deshabilitado   // usuario inactivo o cliente sin acceso al portal
}

public class ResultadoLogin
{
    public EstadoLogin Estado { get; init; }
    public UsuarioSesion? Usuario { get; init; }     // solo si Estado = Exitoso
    public DateTime? BloqueadoHasta { get; init; }   // solo si Estado = Bloqueado
}
