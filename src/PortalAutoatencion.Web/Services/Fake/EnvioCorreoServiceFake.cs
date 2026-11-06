// ============================================================
// EnvioCorreoServiceFake
// No envía correos: escribe el enlace en la terminal (dotnet watch)
// para poder probar la recuperación sin servidor de correo.
// ============================================================

namespace PortalAutoatencion.Web.Services.Fake;

public class EnvioCorreoServiceFake : IEnvioCorreoService
{
    private readonly ILogger<EnvioCorreoServiceFake> _log;

    public EnvioCorreoServiceFake(ILogger<EnvioCorreoServiceFake> log)
    {
        _log = log;
    }

    public Task EnviarCredencialesAsync(string correo, string nombre, string passwordTemporal, string urlLogin, int idUsuarioPortal)
    {
        _log.LogInformation("Correo simulado para {Correo} — contraseña temporal: {Pass} — {Url}", correo, passwordTemporal, urlLogin);
        return Task.CompletedTask;
    }

    public Task EnviarRecuperacionAsync(string correo, string enlace, int idUsuarioPortal)
    {
        _log.LogInformation("Correo simulado para {Correo} — enlace de recuperación: {Enlace}", correo, enlace);
        return Task.CompletedTask;
    }
}
