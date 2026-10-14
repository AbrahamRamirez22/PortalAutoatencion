// ============================================================
// IRecuperacionService
// Recuperación de contraseña con enlace temporal (acuerdo con Carlos):
// - El token vence en 15 minutos y sirve una sola vez.
// - Se guarda el hash del token, nunca el token.
// - Pedir otro enlace anula el anterior.
// ============================================================

using PortalAutoatencion.Web.Models;

namespace PortalAutoatencion.Web.Services;

public interface IRecuperacionService
{
    // Crea el token si el correo existe; null si no existe.
    // (La pantalla muestra el mismo mensaje en ambos casos.)
    string? GenerarToken(string correo);

    // Revisa si el enlace todavía sirve.
    EstadoToken Verificar(string? token);

    // Cambia la contraseña y anula el token. false si el token no sirve.
    bool Restablecer(string token, string nuevaPassword);
}
