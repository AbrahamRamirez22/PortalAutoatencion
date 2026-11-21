using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MimeKit;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Services.Reporte;
using System.Net;
using System.Text;

namespace PortalAutoatencion.Web.Services.Sql
{
    public class AlertaAduaneraServiceSql : IAlertaAduaneraService
    {
        private static readonly SemaphoreSlim _lock = new(1, 1);   // evita ciclos simultáneos (doble envío)

        private readonly PortalDbContext _db;
        private readonly ICorreoReporteService _correo;
        private readonly ReportesSettings _cfg;
        private readonly IBitacoraService _bitacora;

        public AlertaAduaneraServiceSql(PortalDbContext db, ICorreoReporteService correo, IOptions<ReportesSettings> cfg, IBitacoraService bitacora)
        {
            _db = db; _correo = correo; _cfg = cfg.Value; _bitacora = bitacora;
        }

        private record ReglaInfo(int IdRegla, int Dias, bool IsActivo);
        private record OrdenInfo(int IdOrdenIngreso, int IdCliente, string Orden, string Dua, string Descripcion, DateTime FechaIngreso, DateTime Vence);
        private record Pendiente(OrdenInfo Orden, ReglaInfo Regla, int DiasRestantes, decimal SaldoBultos);

        public async Task<ResultadoAlertas> EjecutarAsync(CancellationToken ct = default)
        {
            await _lock.WaitAsync(ct);
            try
            {
                var ahora = HoraLocal.Ahora();
                if (ahora.Hour < _cfg.HoraInicioAlertas) return new ResultadoAlertas(0, 0, 0);
                var hoy = ahora.Date;

                // 1. Reglas (umbrales) -------------------------------------------------------------
                var reglas = await _db.Set<ReglaAlertaPermanencium>()
                                      .Select(r => new ReglaInfo(r.IdRegla, r.DiasAnticipacion, r.IsActivo))
                                      .AsNoTracking().ToListAsync(ct);
                var activas = reglas.Where(r => r.IsActivo).ToList();
                if (activas.Count == 0) return new ResultadoAlertas(0, 0, 0);
                var limite = hoy.AddDays(activas.Max(r => r.Dias) + 1);

                // 2. Órdenes aduaneras que aún no vencen y ya entraron al umbral más amplio ---------
                var ordenesRaw = await _db.OrdenIngresos
                    .Where(o => o.IsAduanero && o.FechaVencimientoRegimen != null
                                && o.FechaVencimientoRegimen >= DateOnly.FromDateTime(hoy) && o.FechaVencimientoRegimen < DateOnly.FromDateTime(limite))
                    .Select(o => new
                    {
                        o.IdOrdenIngreso,
                        o.IdCliente,
                        o.Ano,
                        o.Correlativo,
                        o.Dua,
                        o.FechaIngreso,
                        o.DescripcionMercaderia,
                        o.FechaVencimientoRegimen
                    })
                    .AsNoTracking().ToListAsync(ct);
                if (ordenesRaw.Count == 0) return new ResultadoAlertas(0, 0, 0);

                var ordenes = ordenesRaw.Select(o => new OrdenInfo(o.IdOrdenIngreso, o.IdCliente, $"{o.Ano}-{o.Correlativo}",
                    o.Dua ?? "", o.DescripcionMercaderia ?? "", ((DateTime)o.FechaIngreso).Date, (o.FechaVencimientoRegimen!.Value.ToDateTime(TimeOnly.MinValue)).Date)).ToList();
                var idsOrden = ordenes.Select(o => o.IdOrdenIngreso).ToList();

                // 3. Saldos SOLO de esas órdenes (ingresado - entregado) ----------------------------
                var detalle = await (from d in _db.DetOrdenIngresos
                                     where idsOrden.Contains(d.IdOrdenIngreso)
                                     select new { d.IdDetOrdenIngreso, d.IdOrdenIngreso, Ingresado = (decimal)d.CantidadBulto })
                                    .AsNoTracking().ToListAsync(ct);
                var idsDet = detalle.Select(x => x.IdDetOrdenIngreso).ToList();

                var entregado = await (from dc in _db.DetConstanciaEntregas
                                       join da in _db.DetAutorizacionRetiros on dc.IdDetAutorizacionRetiro equals da.IdDetAutorizacionRetiro
                                       where idsDet.Contains(da.IdDetOrdenIngreso)
                                       group dc by da.IdDetOrdenIngreso into g
                                       select new { Id = g.Key, Total = g.Sum(x => (decimal)x.CantidadBulto) })
                                      .ToDictionaryAsync(x => x.Id, x => x.Total, ct);

                // El detalle (productos/lotes) solo sirve para calcular el saldo de la orden; no se lista en el correo.
                var saldoPorOrden = detalle
                    .GroupBy(d => d.IdOrdenIngreso)
                    .ToDictionary(g => g.Key, g => g.Sum(d => Math.Max(0m,
                        d.Ingresado - (entregado.TryGetValue(d.IdDetOrdenIngreso, out var e) ? e : 0m))));

                // 4. Qué regla le toca a cada orden --------------------------------------------------
                // Una orden recibe UNA alerta por ciclo: la regla más urgente que ya le corresponde y que no
                // quedó superada por una alerta enviada de un umbral menor (evita 3 correos si entra con 5 días).
                var existentes = await _db.Set<AlertaVencimientoAduanero>()
                                          .Where(a => idsOrden.Contains(a.IdOrdenIngreso)).ToListAsync(ct);
                var diasPorRegla = reglas.ToDictionary(r => r.IdRegla, r => r.Dias);

                var pendientes = new List<Pendiente>();
                foreach (var o in ordenes)
                {
                    if (!saldoPorOrden.TryGetValue(o.IdOrdenIngreso, out var saldo) || saldo <= 0) continue;   // sin saldo: no se alerta
                    var dias = (o.Vence - hoy).Days;

                    var diasEnviados = existentes
                        .Where(a => a.IdOrdenIngreso == o.IdOrdenIngreso && a.Estado == "Enviada" && diasPorRegla.ContainsKey(a.IdRegla))
                        .Select(a => diasPorRegla[a.IdRegla]).ToList();
                    var avisadoMin = diasEnviados.Count > 0 ? diasEnviados.Min() : int.MaxValue;

                    var regla = activas.Where(r => dias <= r.Dias && r.Dias < avisadoMin).OrderBy(r => r.Dias).FirstOrDefault();
                    if (regla is not null) pendientes.Add(new Pendiente(o, regla, dias, saldo));
                }
                if (pendientes.Count == 0) return new ResultadoAlertas(0, 0, 0);

                // 5. Destinatarios por cliente -------------------------------------------------------
                var clientes = pendientes.Select(p => p.Orden.IdCliente).Distinct().ToList();
                var clientesN = clientes.Select(c => (int?)c).ToList();

                var nombres = await _db.Clientes.Where(c => clientes.Contains(c.IdCliente))
                                      .Select(c => new { c.IdCliente, c.NombreCliente, c.CorreosAlertaAduana })
                                      .AsNoTracking().ToListAsync(ct);
                var usuarios = (await _db.Set<UsuarioPortal>()
                                      .Where(u => u.IsActivo && u.Perfil == "Cliente" && clientesN.Contains(u.IdCliente))
                                      .Select(u => new { u.IdCliente, u.Correo }).AsNoTracking().ToListAsync(ct))
                               .GroupBy(u => (int)u.IdCliente!)
                               .ToDictionary(g => g.Key, g => g.SelectMany(x => Parsear(x.Correo)).ToList());
                var deReportes = (await _db.Set<ReporteProgramado>()
                                      .Where(r => r.IsActivo && clientes.Contains(r.IdCliente))
                                      .Select(r => new { r.IdCliente, r.CorreosDestinatarios }).AsNoTracking().ToListAsync(ct))
                                 .GroupBy(r => r.IdCliente)
                                 .ToDictionary(g => g.Key, g => g.SelectMany(x => Parsear(x.CorreosDestinatarios)).ToList());

                // 6. Un correo por cliente + una fila de alerta por orden -----------------------------
                int enviadas = 0, errores = 0;
                bool modoPrueba = !string.IsNullOrWhiteSpace(_cfg.CorreoPruebas);

                foreach (var grupo in pendientes.GroupBy(p => p.Orden.IdCliente))
                {
                    var cli = nombres.First(c => c.IdCliente == grupo.Key);
                    var correos = new List<string>();
                    if (usuarios.TryGetValue(grupo.Key, out var u1)) correos.AddRange(u1);
                    if (deReportes.TryGetValue(grupo.Key, out var u2)) correos.AddRange(u2);

                    correos.AddRange(Parsear(cli.CorreosAlertaAduana));

                    var destinatarios = correos.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

                    if (modoPrueba) destinatarios = Parsear(_cfg.CorreoPruebas);

                    var filas = new List<AlertaVencimientoAduanero>();
                    foreach (var p in grupo)
                    {
                        var alerta = existentes.FirstOrDefault(a => a.IdOrdenIngreso == p.Orden.IdOrdenIngreso && a.IdRegla == p.Regla.IdRegla);
                        if (alerta is null)
                        {
                            alerta = new AlertaVencimientoAduanero { IdOrdenIngreso = p.Orden.IdOrdenIngreso, IdRegla = p.Regla.IdRegla };
                            _db.Add(alerta);
                        }
                        alerta.FechaVencimiento = DateOnly.FromDateTime(p.Orden.Vence);
                        filas.Add(alerta);
                    }

                    string? error = null;
                    try
                    {
                        if (destinatarios.Count == 0)
                        {
                            throw new InvalidOperationException("El cliente no tiene correos destinatarios para la alerta.");
                        }
                        var asunto = $"Alerta de vencimiento de depósito aduanero - {cli.NombreCliente} ({grupo.Count()} orden(es))";
                        await _correo.EnviarSinAdjuntoAsync(destinatarios, asunto, ConstruirCorreo(cli.NombreCliente, grupo.OrderBy(p => p.Orden.Vence).ToList()), ct);

                    } catch (Exception ex)
                    {
                        error = ex.Message;
                        //registrando en bitacora de auditoria el error de envio
                        await RegistrarBitacoraAsync(null, "", error, null);
                    }

                    var momento = HoraLocal.Ahora();
                    foreach (var a in filas)
                    {
                        a.FechaAlerta = momento;
                        a.CorreosNotificados = (modoPrueba ? "PRUEBA: " : "") + string.Join(";", destinatarios);
                        a.Estado = error is null ? "Enviada" : "Error";
                        a.MensajeError = error is null ? null : (error.Length > 500 ? error[..500] : error);
                    }
                    await _db.SaveChangesAsync(ct);

                    //registrando en bitacora de auditoria
                    foreach (var p in grupo)
                    {
                        var alerta = filas.First(a => a.IdOrdenIngreso == p.Orden.IdOrdenIngreso && a.IdRegla == p.Regla.IdRegla);
                        await RegistrarBitacoraAsync(null, alerta.IdAlerta.ToString(), error, p.Orden);
                    }
                    if (error is null) enviadas += filas.Count; else errores += filas.Count;
                }

                return new ResultadoAlertas(pendientes.Count, enviadas, errores);
            } finally { _lock.Release(); }
        }

        // ---------- Utilitarios ----------
        private async Task RegistrarBitacoraAsync(int? idUsuario, string idAlerta, string? error, OrdenInfo? orden)
        {
            try
            {
                // registrando en la bitacora para auditorias de envio automatico de alerta aduanera
                await _bitacora.CrearBitacoraAsync("Ejecutar Alerta Venc.Aduanero", "AlertaVencimientoAduanero", "AlertaVencimientoAduanero", idAlerta, error is null ? "Exitoso" : "Fallido", error is null ? $"Alerta Enviada y registrada: Orden {orden?.Orden}" : $"Error: {error}");
            } catch { /* la bitácora nunca debe tumbar el envío */ }
        }
        private static List<string> Parsear(string? texto) =>
            (texto ?? "").Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                         .Where(c => MailboxAddress.TryParse(c, out _)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        private static string H(string? s) => WebUtility.HtmlEncode(s ?? "");

        private static string ConstruirCorreo(string cliente, List<Pendiente> items)
        {
            const string th = "style='text-align:left;padding:6px 10px;background:#f1f3f5;border:1px solid #dee2e6'";
            const string td = "style='padding:6px 10px;border:1px solid #dee2e6'";
            const string tdr = "style='padding:6px 10px;border:1px solid #dee2e6;text-align:right'";

            var sb = new StringBuilder();
            sb.Append("<div style='font-family:Segoe UI,Arial,sans-serif;font-size:14px;color:#222'>");
            sb.Append("<p>Estimado cliente:</p>");
            sb.Append($"<p>Las siguientes órdenes de ingreso de <b>{H(cliente)}</b> en depósito aduanero se acercan al vencimiento de su plazo de permanencia. ");
            sb.Append("Le recomendamos gestionar su retiro o regularización antes de la fecha de vencimiento.</p>");

            sb.Append("<table style='border-collapse:collapse;font-size:13px'><thead><tr>");
            sb.Append($"<th {th}>Orden de ingreso</th><th {th}>DUA</th><th {th}>Fecha de ingreso</th><th {th}>Descripción</th>");
            sb.Append($"<th {th}>Saldo (bultos)</th><th {th}>Vence</th><th {th}>Días restantes</th>");
            sb.Append("</tr></thead><tbody>");
            foreach (var p in items)
            {
                sb.Append($"<tr><td {td}>{H(p.Orden.Orden)}</td><td {td}>{H(p.Orden.Dua)}</td>");
                sb.Append($"<td {td}>{p.Orden.FechaIngreso:dd/MM/yyyy}</td><td {td}>{H(p.Orden.Descripcion)}</td>");
                sb.Append($"<td {tdr}>{p.SaldoBultos:N0}</td><td {td}>{p.Orden.Vence:dd/MM/yyyy}</td>");
                sb.Append($"<td {tdr}>{p.DiasRestantes}</td></tr>");
            }
            sb.Append("</tbody></table>");

            sb.Append("<p style='color:#666;font-size:12px;margin-top:16px'>Este mensaje se genera automáticamente desde el Portal de Autoatención. ");
            sb.Append("Puede consultar el detalle de sus existencias y plazos en el portal.</p></div>");
            return sb.ToString();
        }

    }
}