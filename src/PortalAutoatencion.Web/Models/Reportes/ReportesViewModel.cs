// ============================================================
// ReportesViewModel
// Reportes programados (OE1, indicador PCR): reportes que se
// envían solos por correo a cada cliente (existencias, estado
// de cuenta...) y el historial de cada envío con su plazo.
// Tablas: ReporteProgramado y EjecucionReporte.
// ============================================================

namespace PortalAutoatencion.Web.Models.Reportes;

public class ReportesViewModel
{
    public List<ReporteItem> Reportes { get; set; } = [];
    public List<ClienteReporte> Clientes { get; set; } = [];
    public int? IdCliente { get; set; }                 // filtro

    // Resumen (envíos de los últimos 30 días)
    public int Activos => Reportes.Count(r => r.Activo);
    public List<EjecucionItem> EnviosRecientes =>
        Reportes.SelectMany(r => r.Ejecuciones).Where(e => e.FechaLimite >= HoraLocal.Ahora().Date.AddDays(-30)).ToList();
    public int EnviadosEnPlazo => EnviosRecientes.Count(e => e.PlazoCumplido == true);
    public int ConProblema => EnviosRecientes.Count(e => e.Estado == EstadoEjecucion.Fallido || e.PlazoCumplido == false);

    // PCR: % de envíos en plazo (meta 100%)
    public int PorcentajeEnPlazo => EnviosRecientes.Count == 0 ? 0 : EnviadosEnPlazo * 100 / EnviosRecientes.Count;
}

public record ClienteReporte(int IdCliente, string Nombre);

// ------------------------------------------------------------
// Un reporte programado
// ------------------------------------------------------------
public class ReporteItem
{
    public int IdReporteProgramado { get; set; }
    public int IdCliente { get; set; }
    public string Cliente { get; set; } = "";
    public string TipoReporte { get; set; } = "";
    public string Frecuencia { get; set; } = "";        // Mensual, Semanal
    public int DiaEjecucion { get; set; }               // mensual: día del mes; semanal: 1 = lunes
    public TimeSpan HoraEjecucion { get; set; }
    public int ToleranciaMinutos { get; set; }
    public string CorreosDestinatarios { get; set; } = "";   // separados por ;
    public bool Activo { get; set; }
    public List<EjecucionItem> Ejecuciones { get; set; } = [];   // la más reciente primero

    public EjecucionItem? UltimaEjecucion => Ejecuciones.FirstOrDefault();

    // Ej.: "Mensual · día 5 · 08:00" o "Semanal · lunes · 08:00"
    public string Programacion => Frecuencia == FrecuenciaReporte.Semanal
        ? $"Semanal · {Capacidad.DiasSemana.Nombre(DiaEjecucion).ToLower()} · {HoraEjecucion:hh\\:mm}"
        : $"Mensual · día {DiaEjecucion} · {HoraEjecucion:hh\\:mm}";

    public string[] Correos => CorreosDestinatarios.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

// ------------------------------------------------------------
// Un envío (EjecucionReporte)
// ------------------------------------------------------------
public class EjecucionItem
{
    public DateTime FechaLimite { get; set; }           // fecha programada + tolerancia
    public DateTime? FechaEnvio { get; set; }
    public string Estado { get; set; } = "";            // Pendiente, Enviado, Fallido
    public string? MensajeError { get; set; }

    // Igual que la columna calculada IsPlazoCumplido de la BD (null si aún no vence)
    public bool? PlazoCumplido => FechaEnvio is not null
        ? FechaEnvio <= FechaLimite
        : (FechaLimite < DateTime.Now ? false : null);
}

public class NuevoReporteForm
{
    public int IdCliente { get; set; }
    public string? TipoReporte { get; set; }
    public string? Frecuencia { get; set; }
    public int DiaEjecucion { get; set; }
    public TimeSpan? HoraEjecucion { get; set; }
    public int ToleranciaMinutos { get; set; } = 60;
    public string? CorreosDestinatarios { get; set; }
}

// ------------------------------------------------------------
// Valores fijos
// ------------------------------------------------------------
public static class FrecuenciaReporte
{
    public const string Mensual = "Mensual";
    public const string Semanal = "Semanal";
    public static readonly string[] Todas = [Mensual, Semanal];
}

public static class TiposReporte
{
    public static readonly string[] Todos = ["Existencias", "Estado de cuenta", "Permanencia aduanera", "Movimientos"];
}

public static class EstadoEjecucion
{
    public const string Pendiente = "Pendiente";
    public const string Enviado = "Enviado";
    public const string Fallido = "Fallido";
}
