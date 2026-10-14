// ============================================================
// IEnvioCorreoService
// Envío de correos del portal.
// - Ahora: EnvioCorreoServiceFake (lo escribe en la consola)
// - Después: envío real (SMTP) del backend
// ============================================================

namespace PortalAutoatencion.Web.Services;

public interface IEnvioCorreoService
{
    void EnviarRecuperacion(string correo, string enlace);
}
