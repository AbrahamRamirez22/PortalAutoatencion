using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PortalAutoatencion.Web.Services;
using PortalAutoatencion.Web.Services.Reporte;
using System.Security.Cryptography;
using System.Text;

namespace PortalAutoatencion.Web.Controllers
{
    [ApiController]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [Route("api/cron/reportes")]
    public class EjecucionReporteCronController : ControllerBase
    {
        private readonly IEjecucionReporteService _svc;
        private readonly ReportesSettings _cfg;
        private readonly IAlertaAduaneraService _alertas;

        public EjecucionReporteCronController( IEjecucionReporteService  svc, IOptions<ReportesSettings> cfg, IAlertaAduaneraService alertas)
        {
            _svc = svc; _cfg = cfg.Value; _alertas = alertas;
        }

        [HttpPost("ejecutar")]
        public async Task<IActionResult> Ejecutar()
        {
            if (!ClaveValida(Request.Headers["X-Cron-Key"].ToString())) return Unauthorized();

            // CancellationToken.None: si el cron corta la conexión, el envío en curso no se aborta a la mitad.
            object resultado;
            try { resultado = await _svc.EjecutarCicloAsync(CancellationToken.None); }
            catch (Exception ex) { resultado = new { error = ex.Message }; }

            //alertas aduaneras
            object alertas;
            try { alertas = await _alertas.EjecutarAsync(CancellationToken.None); }
            catch (Exception ex) { alertas = new { error = ex.Message }; }

            return Ok(new { resultado, alertas });
        }

        private bool ClaveValida(string recibida)
        {
            if (string.IsNullOrWhiteSpace(_cfg.CronKey) || string.IsNullOrEmpty(recibida)) return false;
            var a = SHA256.HashData(Encoding.UTF8.GetBytes(recibida));
            var b = SHA256.HashData(Encoding.UTF8.GetBytes(_cfg.CronKey));
            return CryptographicOperations.FixedTimeEquals(a, b);
        }

    }
}
