using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MimeKit;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Models;   // UsuarioPortal, ReglaAlertaPermanencia, AlertaVencimientoAduanero, ReporteProgramado
namespace PortalAutoatencion.Web.Services
{
    public record ResultadoAlertas(int OrdenesAlertadas, int Enviadas, int Errores);
    public interface IAlertaAduaneraService
    {
        /// <summary>Detecta las órdenes aduaneras que llegaron a un umbral de aviso y envía un correo por cliente. Lo llama el cron.</summary>
        Task<ResultadoAlertas> EjecutarAsync(CancellationToken ct = default);
    }
}
