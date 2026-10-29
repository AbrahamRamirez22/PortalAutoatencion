// ============================================================
// ReporteProgramadoServiceFake
// Implementación de prueba de IReporteProgramadoService.
// Reportes de ejemplo con su historial de envíos de los últimos
// meses. Lo que se cree o pause se pierde al reiniciar la app.
// ============================================================

using System.Net.Mail;
using PortalAutoatencion.Web.Models.Reportes;
using static PortalAutoatencion.Web.Services.Fake.DatosPrueba;

namespace PortalAutoatencion.Web.Services.Fake;

public class ReporteProgramadoServiceFake : IReporteProgramadoService
{
    private static readonly List<ReporteItem> Reportes = CrearReportes();

    public Task<List<ReporteItem>> ObtenerAsync(int? idCliente = null)
    {
        var lista = Reportes
            .Where(r => idCliente is null || r.IdCliente == idCliente)
            .OrderBy(r => r.Cliente).ThenBy(r => r.TipoReporte)
            .ToList();
        return Task.FromResult(lista);
    }

    public Task<List<ClienteReporte>> ObtenerClientesAsync() =>
        Task.FromResult(Clientes
            .Where(c => c.IsPortalActivo)
            .OrderBy(c => c.NombreCliente)
            .Select(c => new ClienteReporte(c.IdCliente, c.NombreCliente))
            .ToList());

    public Task<ResultadoOperacion> CrearAsync(NuevoReporteForm datos)
    {
        // 1. Datos completos y válidos
        var cliente = Clientes.FirstOrDefault(c => c.IdCliente == datos.IdCliente && c.IsPortalActivo);
        if (cliente is null)
            return Resultado(ResultadoOperacion.Error("Elige el cliente."));
        if (!TiposReporte.Todos.Contains(datos.TipoReporte))
            return Resultado(ResultadoOperacion.Error("Elige el tipo de reporte."));
        if (!FrecuenciaReporte.Todas.Contains(datos.Frecuencia))
            return Resultado(ResultadoOperacion.Error("Elige la frecuencia."));

        // Mensual: del 1 al 28 (todos los meses tienen esos días). Semanal: lunes (1) a domingo (7).
        var maxDia = datos.Frecuencia == FrecuenciaReporte.Mensual ? 28 : 7;
        if (datos.DiaEjecucion < 1 || datos.DiaEjecucion > maxDia)
            return Resultado(ResultadoOperacion.Error(datos.Frecuencia == FrecuenciaReporte.Mensual
                ? "El día del mes debe estar entre 1 y 28."
                : "Elige el día de la semana."));
        if (datos.HoraEjecucion is null)
            return Resultado(ResultadoOperacion.Error("Ingresa la hora de envío."));
        if (datos.ToleranciaMinutos is < 0 or > 1440)
            return Resultado(ResultadoOperacion.Error("La tolerancia debe estar entre 0 y 1440 minutos."));

        // 2. Correos: uno o varios separados por ; (máx. 500 caracteres en la BD)
        var correos = (datos.CorreosDestinatarios ?? "")
            .Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(c => c.ToLower())
            .Distinct()
            .ToList();
        if (correos.Count == 0)
            return Resultado(ResultadoOperacion.Error("Ingresa al menos un correo."));
        var invalido = correos.FirstOrDefault(c => !MailAddress.TryCreate(c, out var m) || m.Address != c);
        if (invalido is not null)
            return Resultado(ResultadoOperacion.Error($"El correo \"{invalido}\" no es válido."));
        var texto = string.Join(";", correos);
        if (texto.Length > 500)
            return Resultado(ResultadoOperacion.Error("Hay demasiados correos (máx. 500 caracteres)."));

        // 3. No repetir el mismo tipo de reporte para el mismo cliente
        if (Reportes.Any(r => r.IdCliente == cliente.IdCliente && r.TipoReporte == datos.TipoReporte))
            return Resultado(ResultadoOperacion.Error($"{cliente.NombreCliente} ya tiene un reporte de {datos.TipoReporte}."));

        // 4. Guardar
        Reportes.Add(new ReporteItem
        {
            IdReporteProgramado = Reportes.Max(r => r.IdReporteProgramado) + 1,
            IdCliente = cliente.IdCliente,
            Cliente = cliente.NombreCliente,
            TipoReporte = datos.TipoReporte!,
            Frecuencia = datos.Frecuencia!,
            DiaEjecucion = datos.DiaEjecucion,
            HoraEjecucion = datos.HoraEjecucion.Value,
            ToleranciaMinutos = datos.ToleranciaMinutos,
            CorreosDestinatarios = texto,
            Activo = true
        });

        return Resultado(ResultadoOperacion.Ok($"Se programó el reporte de {datos.TipoReporte} para {cliente.NombreCliente}"));
    }

    public Task<ResultadoOperacion> CambiarEstadoAsync(int idReporteProgramado, bool activo)
    {
        var reporte = Reportes.FirstOrDefault(r => r.IdReporteProgramado == idReporteProgramado);
        if (reporte is null)
            return Resultado(ResultadoOperacion.Error("El reporte ya no existe."));

        reporte.Activo = activo;
        return Resultado(ResultadoOperacion.Ok(activo
            ? $"Se reactivó el reporte de {reporte.TipoReporte} para {reporte.Cliente}"
            : $"Se pausó el reporte de {reporte.TipoReporte} para {reporte.Cliente}: no se enviará hasta reactivarlo."));
    }

    private static Task<ResultadoOperacion> Resultado(ResultadoOperacion r) => Task.FromResult(r);

    // ------------------------------------------------------------
    // Reportes de ejemplo con 3 envíos mensuales cada uno
    // ------------------------------------------------------------
    private static List<ReporteItem> CrearReportes()
    {
        var reportes = new List<ReporteItem>
        {
            Nuevo(1, 1, "Existencias",          FrecuenciaReporte.Mensual, 1, 8,  "cliente@alicorp.pe;comex@alicorp.com.pe"),
            Nuevo(2, 1, "Estado de cuenta",     FrecuenciaReporte.Mensual, 5, 9,  "cliente@alicorp.pe"),
            Nuevo(3, 1, "Permanencia aduanera", FrecuenciaReporte.Semanal, 1, 8,  "aduanas@alicorp.com.pe"),
            Nuevo(4, 2, "Existencias",          FrecuenciaReporte.Mensual, 1, 8,  "importaciones@gloria.com.pe"),
            Nuevo(5, 2, "Estado de cuenta",     FrecuenciaReporte.Mensual, 5, 9,  "cliente@gloria.pe", activo: false),
        };

        // Historial: (reporte, meses atrás, minutos de demora sobre la hora programada; null = falló)
        (int Id, int Meses, int? Demora)[] envios =
        [
            (1, 1, 2), (1, 2, 5), (1, 3, 1),
            (2, 1, 95), (2, 2, 3), (2, 3, 4),          // el último, fuera de plazo (tolerancia 60 min)
            (4, 1, null), (4, 2, 2), (4, 3, 6),        // el último, fallido
            (5, 2, 1), (5, 3, 2),
        ];

        foreach (var (id, meses, demora) in envios)
        {
            var r = reportes.First(x => x.IdReporteProgramado == id);
            // Último envío programado que ya pasó, y desde ahí hacia atrás mes a mes
            var ultimo = new DateTime(DateTime.Today.Year, DateTime.Today.Month, r.DiaEjecucion).Add(r.HoraEjecucion);
            if (ultimo > DateTime.Now) ultimo = ultimo.AddMonths(-1);
            var programado = ultimo.AddMonths(-(meses - 1));

            r.Ejecuciones.Add(new EjecucionItem
            {
                FechaLimite = programado.AddMinutes(r.ToleranciaMinutos),
                FechaEnvio = demora is null ? null : programado.AddMinutes(demora.Value),
                Estado = demora is null ? EstadoEjecucion.Fallido : EstadoEjecucion.Enviado,
                MensajeError = demora is null ? "No se pudo conectar con el servidor de correo." : null
            });
        }

        // Semanal: los últimos 4 lunes, todos en plazo
        var semanal = reportes.First(x => x.IdReporteProgramado == 3);
        var lunes = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
        for (var i = 0; i < 4; i++)
        {
            var programado = lunes.AddDays(-7 * i).Add(semanal.HoraEjecucion);
            if (programado > DateTime.Now) continue;
            semanal.Ejecuciones.Add(new EjecucionItem
            {
                FechaLimite = programado.AddMinutes(semanal.ToleranciaMinutos),
                FechaEnvio = programado.AddMinutes(1),
                Estado = EstadoEjecucion.Enviado
            });
        }

        foreach (var r in reportes)
            r.Ejecuciones = r.Ejecuciones.OrderByDescending(e => e.FechaLimite).ToList();

        return reportes;
    }

    private static ReporteItem Nuevo(int id, int idCliente, string tipo, string frecuencia, int dia, int hora, string correos, bool activo = true) =>
        new()
        {
            IdReporteProgramado = id,
            IdCliente = idCliente,
            Cliente = Clientes.First(c => c.IdCliente == idCliente).NombreCliente,
            TipoReporte = tipo,
            Frecuencia = frecuencia,
            DiaEjecucion = dia,
            HoraEjecucion = TimeSpan.FromHours(hora),
            ToleranciaMinutos = 60,
            CorreosDestinatarios = correos,
            Activo = activo
        };
}
