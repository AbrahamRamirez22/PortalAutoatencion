using System.Net;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using PortalAutoatencion.Web.Services.Reporte;

namespace PortalAutoatencion.Web.Services;

/*public class SmtpOpciones
{
    public string Servidor { get; set; } = "";
    public int Puerto { get; set; } = 465;
    // Auto | StartTls | SslOnConnect  (587 → StartTls, 465 → SslOnConnect)
    public string Seguridad { get; set; } = "SslOnConnect";
    public string Usuario { get; set; } = "";
    public string Password { get; set; } = "";
    public string Remitente { get; set; } = "";
    public string NombreRemitente { get; set; } = "Portal de Autoatención";
}*/

public class EnvioCorreoServiceSmtp : IEnvioCorreoService
{
    private readonly SmtpSettings _o;
    private readonly ILogger<EnvioCorreoServiceSmtp> _log;
    private readonly IBitacoraService _bitacoraService;

    public EnvioCorreoServiceSmtp(IOptions<SmtpSettings> opciones, ILogger<EnvioCorreoServiceSmtp> log, IBitacoraService bitacoraService)
    {
        _o = opciones.Value;
        _log = log;
        _bitacoraService = bitacoraService;
    }

    public Task EnviarRecuperacionAsync(string correo, string enlace, int idUsuarioPortal) =>
        EnviarAsync(
            correo,
            "Recupera tu contraseña",
            $"""
            <p>Recibimos una solicitud para restablecer tu contraseña.</p>
            <p>Crea una nueva desde este enlace (vence en 15 minutos y sirve una sola vez):</p>
            <p><a href="{enlace}">{enlace}</a></p>
            <p>Si no lo solicitaste, ignora este mensaje.</p>
            """,
            $"Crea una nueva contraseña desde este enlace (vence en 15 minutos): {enlace}",
            idUsuarioPortal);

    public Task EnviarCredencialesAsync(string correo, string nombre, string passwordTemporal, string urlLogin, int idUsuarioPortal) =>
        EnviarAsync(
            correo,
            "Tu acceso al Portal de Autoatención",
            $"""
            <p>Hola {WebUtility.HtmlEncode(nombre)},</p>
            <p>Se creó tu cuenta en el Portal de Autoatención.</p>
            <p><b>Usuario:</b> {WebUtility.HtmlEncode(correo)}<br/>
               <b>Contraseña temporal:</b> {WebUtility.HtmlEncode(passwordTemporal)}</p>
            <p>Ingresa en <a href="{urlLogin}">{urlLogin}</a>. Al iniciar sesión se te pedirá crear tu propia contraseña.</p>
            """,
            $"Usuario: {correo}\nContraseña temporal: {passwordTemporal}\nIngresa en {urlLogin} y crea tu propia contraseña.",
            idUsuarioPortal);

    private async Task EnviarAsync(string para, string asunto, string html, string texto, int idUsuarioPortal)
    {
        var mensaje = new MimeMessage();
        mensaje.From.Add(new MailboxAddress(_o.NombreRemitente, _o.Remitente));
        mensaje.To.Add(MailboxAddress.Parse(para));
        mensaje.Subject = asunto;
        mensaje.Body = new BodyBuilder { HtmlBody = html, TextBody = texto }.ToMessageBody();

        var seguridad = Enum.TryParse<SecureSocketOptions>(_o.Seguridad, ignoreCase: true, out var s)
            ? s
            : SecureSocketOptions.Auto;

        using var smtp = new SmtpClient { Timeout = 20_000 };   // 20 s: no dejar la pantalla colgada

        try
        {
            await smtp.ConnectAsync(_o.Servidor, _o.Puerto, seguridad);

            if (!string.IsNullOrWhiteSpace(_o.Usuario))
                await smtp.AuthenticateAsync(_o.Usuario, _o.Password);

            await smtp.SendAsync(mensaje);
            await smtp.DisconnectAsync(true);
            //
            //envio de correo exitoso, registro en bitácora
            await RegistrarBitacora("Exitoso", $"Correo enviado a {para} con el asunto {asunto}", idUsuarioPortal.ToString());
            //
            //
        } catch (Exception ex)
        {
            // El detalle técnico queda en el log; quien llama decide qué mostrar al usuario
            _log.LogError(ex, "Falló el envío de correo a {Para} vía {Servidor}:{Puerto}", para, _o.Servidor, _o.Puerto);
            //
            //correo no enviado, registro en bitácora
            await RegistrarBitacora("Fallido", $"Correo no enviado a {para} con el asunto {asunto}. Error: {ex.Message}", idUsuarioPortal.ToString());
            throw;   // quien llama avisa en pantalla que el correo no se envió
        }
    }
    private async Task RegistrarBitacora(string resultado, string detalle, string idAfectado)
    {
        //obtención de permanencias exitosa, registro en bitácora
        await _bitacoraService.CrearBitacoraAsync("Enviar correo con credenciales temporales", "Crear usuario portal", "UsuarioPortal", idAfectado, resultado, detalle);
    }
}