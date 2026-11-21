using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace PortalAutoatencion.Web.Services.Reporte
{
    public class CorreoReporteService : ICorreoReporteService
    {
        private readonly SmtpSettings _smtp;
        public CorreoReporteService(IOptions<SmtpSettings> smtp) => _smtp = smtp.Value;

        public async Task EnviarAsync(IEnumerable<string> para, string asunto, string cuerpoHtml, string nombreArchivo, byte[] contenido, CancellationToken ct = default)
        {
            var msg = new MimeMessage();
            msg.From.Add(new MailboxAddress(_smtp.NombreRemitente, _smtp.Remitente));
            foreach (var d in para) msg.To.Add(MailboxAddress.Parse(d));
            msg.Subject = asunto;

            var body = new BodyBuilder { HtmlBody = cuerpoHtml };
            body.Attachments.Add(nombreArchivo, contenido,
                ContentType.Parse("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"));
            msg.Body = body.ToMessageBody();

            using var client = new SmtpClient { Timeout = 30_000 };
            var seguridad = _smtp.Puerto == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
            await client.ConnectAsync(_smtp.Servidor, _smtp.Puerto, seguridad, ct);
            await client.AuthenticateAsync(_smtp.Usuario, _smtp.Password, ct);
            await client.SendAsync(msg, ct);
            await client.DisconnectAsync(true, ct);
        }

        public async Task EnviarSinAdjuntoAsync(IEnumerable<string> para, string asunto, string cuerpoHtml, CancellationToken ct = default)
        {
            var msg = new MimeMessage();
            msg.From.Add(new MailboxAddress(_smtp.NombreRemitente, _smtp.Remitente));
            foreach (var d in para) msg.To.Add(MailboxAddress.Parse(d));
            msg.Subject = asunto;
            msg.Body = new BodyBuilder { HtmlBody = cuerpoHtml }.ToMessageBody();

            using var client = new SmtpClient { Timeout = 30_000 };
            var seguridad = _smtp.Puerto == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
            await client.ConnectAsync(_smtp.Servidor, _smtp.Puerto, seguridad, ct);
            await client.AuthenticateAsync(_smtp.Usuario, _smtp.Password, ct);
            await client.SendAsync(msg, ct);
            await client.DisconnectAsync(true, ct);
        }
    }
}
