// ============================================================
// IRecuperacionService
// Recuperación de contraseña con enlace temporal (acuerdo con Carlos):
// - El token vence en 15 minutos y sirve una sola vez.
// - Se guarda el hash del token, nunca el token.
// - Pedir otro enlace anula el anterior.
// Asíncrono (Task): el servidor no se queda bloqueado esperando
// a la base de datos y puede atender a otros usuarios mientras tanto.
// ============================================================

using PortalAutoatencion.Web.Models;

namespace PortalAutoatencion.Web.Services;

public interface IRecuperacionService
{
    // Crea el token si el correo existe; null si no existe.
    // (La pantalla muestra el mismo mensaje en ambos casos.)
    Task<string?> GenerarTokenAsync(string correo);

    // Revisa si el enlace todavía sirve.
    Task<EstadoToken> VerificarAsync(string? token);

    // Cambia la contraseña y anula el token. false si el token no sirve.
    Task<bool> RestablecerAsync(string token, string nuevaPassword);
}
