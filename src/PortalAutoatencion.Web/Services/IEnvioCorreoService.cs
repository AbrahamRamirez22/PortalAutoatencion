// ============================================================
// IEnvioCorreoService
// Envío de correos del portal.
// - Ahora: EnvioCorreoServiceFake (lo escribe en la consola)
// - Después: envío real (SMTP) del backend
// Asíncrono (Task): el servidor no se queda bloqueado esperando
// a la base de datos y puede atender a otros usuarios mientras tanto.
// ============================================================

namespace PortalAutoatencion.Web.Services;

public interface IEnvioCorreoService
{
    Task EnviarRecuperacionAsync(string correo, string enlace, int idUsuarioPortal);
    Task EnviarCredencialesAsync(string correo, string nombre, string passwordTemporal, string urlLogin, int idUsuarioPortal);
}
