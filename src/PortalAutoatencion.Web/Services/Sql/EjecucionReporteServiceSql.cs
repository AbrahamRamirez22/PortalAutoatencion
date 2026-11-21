using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MimeKit;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Services.Reporte;
using System.Net;

namespace PortalAutoatencion.Web.Services.Sql
{
    public class EjecucionReporteServiceSql : IEjecucionReporteService
    {
        private const int DiasRetroceso = 3;                       // si el cron estuvo caído, recupera hasta 3 días atrás
        private static readonly SemaphoreSlim _lock = new(1, 1);   // evita ciclos simultáneos (doble envío)

        private readonly PortalDbContext _db;
        private readonly IReporteExcelService _excel;
        private readonly ICorreoReporteService _correo;
        private readonly IBitacoraService _bitacora;
        private readonly IWebHostEnvironment _env;
        private readonly ReportesSettings _cfg;
        public EjecucionReporteServiceSql(PortalDbContext db, IReporteExcelService excel, ICorreoReporteService correo,
        IBitacoraService bitacora, IWebHostEnvironment env, IOptions<ReportesSettings> cfg)
        {
            _db = db; _excel = excel; _correo = correo; _bitacora = bitacora; _env = env; _cfg = cfg.Value;
        }
        // ===================== CICLO AUTOMÁTICO =====================

        public async Task<ResultadoCiclo> EjecutarCicloAsync(CancellationToken ct = default)
        {
            await _lock.WaitAsync(ct);
            try
            {
                var ahora = HoraLocal.Ahora();
                var creadas = await GenerarEjecucionesAsync(ahora, ct);

                var candidatos = await (from e in _db.Set<EjecucionReporte>()
                                        join r in _db.Set<ReporteProgramado>() on e.IdReporteProgramado equals r.IdReporteProgramado
                                        where (e.Estado == "Pendiente" || e.Estado == "Fallido") && r.IsActivo
                                        select new { e.IdEjecucionReporte, e.FechaLimite, r.ToleranciaMinutos })
                                       .AsNoTracking().ToListAsync(ct);

                // Hora programada = FechaLimite - tolerancia. Se envían las que ya llegaron a su hora.
                var ids = candidatos.Where(c => c.FechaLimite.AddMinutes(-c.ToleranciaMinutos) <= ahora)
                                    .OrderBy(c => c.FechaLimite).Select(c => c.IdEjecucionReporte).ToList();

                int env = 0, fall = 0, inc = 0;
                foreach (var id in ids)
                {
                    var estado = (await ProcesarAsync(id, null, ct)).Estado;
                    if (estado == "Enviado") env++;
                    else if (estado == "Incumplido") inc++;
                    else fall++;
                }
                return new ResultadoCiclo(creadas, env, fall, inc);
            } finally { _lock.Release(); }
        }

        /// <summary>Pregenera como 'Pendiente' cada ocurrencia, para que el denominador RCP incluya también las fallidas.</summary>
        private async Task<int> GenerarEjecucionesAsync(DateTime ahora, CancellationToken ct)
        {
            var reportes = await _db.Set<ReporteProgramado>().Where(r => r.IsActivo).AsNoTracking().ToListAsync(ct);
            var desde = ahora.Date.AddDays(-DiasRetroceso);
            var existentes = (await _db.Set<EjecucionReporte>().Where(e => e.FechaLimite >= desde)
                                       .Select(e => new { e.IdReporteProgramado, e.FechaLimite }).ToListAsync(ct))
                             .Select(x => (x.IdReporteProgramado, x.FechaLimite)).ToHashSet();

            int n = 0;
            for (int d = -DiasRetroceso; d <= 0; d++)
            {
                var dia = ahora.Date.AddDays(d);
                foreach (var r in reportes)
                {
                    var ocurrencia = Ocurrencia(r, dia);
                    if (ocurrencia is null || r.FechaRegistro > ocurrencia.Value) continue;
                    var limite = ocurrencia.Value.AddMinutes(r.ToleranciaMinutos);
                    if (existentes.Contains((r.IdReporteProgramado, limite))) continue;

                    _db.Add(new EjecucionReporte { IdReporteProgramado = r.IdReporteProgramado, FechaLimite = limite, Estado = "Pendiente" });
                    n++;
                }
            }

            if (n > 0)
            {
                try { await _db.SaveChangesAsync(ct); } catch (DbUpdateException) { _db.ChangeTracker.Clear(); }   // índice único (reporte, fecha límite): ya existía
            }
            return n;
        }

        private static DateTime? Ocurrencia(ReporteProgramado r, DateTime dia)
        {
            if (r.Frecuencia == "Semanal")
            {
                int iso = dia.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)dia.DayOfWeek;
                return iso == r.DiaEjecucion ? dia.Add(r.HoraEjecucion.ToTimeSpan()) : null;
            }
            // Mensual: si el mes no tiene ese día (ej. 31 en abril) se usa el último día del mes.
            int diaMes = Math.Min(r.DiaEjecucion, DateTime.DaysInMonth(dia.Year, dia.Month));
            return dia.Day == diaMes ? dia.Add(r.HoraEjecucion.ToTimeSpan()) : null;
        }

        // ===================== ENVÍO MANUAL =====================

        public async Task<(bool Ok, string Mensaje)> EnviarAhoraAsync(int id, int? idUsuarioPortal, CancellationToken ct = default)
        {
            await _lock.WaitAsync(ct); // _lock se usa para evitar que el cron y un usuario manual envíen simultáneamente la misma ejecución (doble envío)
            try
            {
                var (estado, error) = await ProcesarAsync(id, idUsuarioPortal, ct);
                return estado == "NoExiste" ? (false, error!)
                     : error is null ? (true, "Reporte enviado correctamente.")
                     : (false, $"No se pudo enviar: {error}");
            } finally { _lock.Release(); }
        }

        // ===================== NÚCLEO =====================

        private async Task<(string Estado, string? Error)> ProcesarAsync(int id, int? idUsuario, CancellationToken ct)
        {
            var ej = await _db.Set<EjecucionReporte>().FirstOrDefaultAsync(e => e.IdEjecucionReporte == id, ct);
            if (ej is null) return ("NoExiste", "La ejecución no existe.");

            var rep = await _db.Set<ReporteProgramado>().AsNoTracking().FirstAsync(r => r.IdReporteProgramado == ej.IdReporteProgramado, ct);
            var cli = await _db.Clientes.AsNoTracking().Where(c => c.IdCliente == rep.IdCliente)
                               .Select(c => new { c.NombreCliente, c.NumeroDocIdentidad}).FirstAsync(ct);

            bool yaEnviada = ej.Estado == "Enviado";   // reenvío: no se toca FechaEnvio ni Estado (no altera el indicador PCR)
            string? error = null;

            try
            {
                var destinatarios = ParsearDestinatarios(rep.CorreosDestinatarios);
                if (destinatarios.Count == 0)
                    throw new InvalidOperationException("El reporte no tiene correos destinatarios válidos.");

                var programada = ej.FechaLimite.AddMinutes(-rep.ToleranciaMinutos);
                var archivo = await _excel.GenerarAsync(rep, cli.NombreCliente, cli.NumeroDocIdentidad, programada, HoraLocal.Ahora(), ct);

                if (!yaEnviada) ej.RutaArchivo = await GuardarRespaldoAsync(archivo, ej.IdEjecucionReporte, ct);

                var asunto = $"Reporte de {rep.TipoReporte.ToLower()} - {cli.NombreCliente} - {programada:dd/MM/yyyy}";
                var cuerpo = $"<p>Estimado cliente:</p>" +
                             $"<p>Adjuntamos el reporte <b>{WebUtility.HtmlEncode(rep.TipoReporte)}</b> ({rep.Frecuencia.ToLower()}) " +
                             $"correspondiente a <b>{WebUtility.HtmlEncode(cli.NombreCliente)}</b>.</p>" +
                             "<p>Este mensaje se genera automáticamente desde el Portal de Autoatención.</p>";

                await _correo.EnviarAsync(destinatarios, asunto, cuerpo, archivo.NombreArchivo, archivo.Contenido, ct);

                if (!yaEnviada)
                {
                    ej.FechaEnvio = HoraLocal.Ahora();   // hora local, tras el envío efectivo
                    ej.Estado = "Enviado";
                    ej.MensajeError = null;
                }
            } catch (Exception ex)
            {
                error = ex.Message;
                if (!yaEnviada)
                {
                    ej.MensajeError = error.Length > 500 ? error[..500] : error;
                    ej.Estado = HoraLocal.Ahora() > ej.FechaLimite ? "Incumplido" : "Fallido";
                }
            }

            await _db.SaveChangesAsync(ct);
            await RegistrarBitacoraAsync(idUsuario, ej.IdEjecucionReporte, error);
            return (ej.Estado, error);
        }

        private static List<string> ParsearDestinatarios(string? texto) =>
            (texto ?? "").Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                         .Where(c => MailboxAddress.TryParse(c, out _)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        private async Task<string> GuardarRespaldoAsync(ReporteArchivo archivo, int idEjecucion, CancellationToken ct)
        {
            var raiz = Path.IsPathRooted(_cfg.RutaArchivos) ? _cfg.RutaArchivos : Path.Combine(_env.ContentRootPath, _cfg.RutaArchivos);
            var ahora = HoraLocal.Ahora();
            var relativa = Path.Combine(ahora.Year.ToString(), ahora.Month.ToString("00"), $"{idEjecucion}_{archivo.NombreArchivo}");
            var completa = Path.Combine(raiz, relativa);
            Directory.CreateDirectory(Path.GetDirectoryName(completa)!);
            await File.WriteAllBytesAsync(completa, archivo.Contenido, ct);
            return relativa.Replace('\\', '/');
        }

        private async Task RegistrarBitacoraAsync(int? idUsuario, int idEjecucion, string? error)
        {
            try
            {
                // AJUSTA esta llamada a la firma real de tu IBitacoraService.CrearBitacoraAsync (acepta IdUsuarioPortal nulo).
                await _bitacora.CrearBitacoraAsync("Ejecutar Envío Programado","EjecucionReporteProgramado", "EjecucionReporte",idEjecucion.ToString(),error is null ? "Exitoso" : "Fallido",error is null?" Se ejecutó correctamente el envío programado del reporte." : $"Error: {error}");
            } catch { /* la bitácora nunca debe tumbar el envío */ }
        }
    }
}