// ============================================================
// CapacidadViewModel
// Configuración de la capacidad de atención en muelle (OE4):
// - Horario semanal: franjas por día con sus cupos (FranjaHoraria)
// - Excepciones: otra capacidad en una fecha puntual, por
//   feriado o mantenimiento (ExcepcionFranjaHoraria)
// ============================================================

namespace PortalAutoatencion.Web.Models.Capacidad;

public class CapacidadViewModel
{
    public List<FranjaHorariaItem> Franjas { get; set; } = [];
    public List<ExcepcionItem> Excepciones { get; set; } = [];   // de hoy en adelante

    // Franjas de un día, ordenadas por hora
    public IEnumerable<FranjaHorariaItem> DelDia(int dia) =>
        Franjas.Where(f => f.DiaSemana == dia).OrderBy(f => f.HoraInicio);
}

// ------------------------------------------------------------
// Una franja del horario semanal
// ------------------------------------------------------------
public class FranjaHorariaItem
{
    public int IdFranjaHoraria { get; set; }
    public int DiaSemana { get; set; }          // ISO: lunes = 1 ... domingo = 7
    public TimeSpan HoraInicio { get; set; }
    public TimeSpan HoraFin { get; set; }
    public int Capacidad { get; set; }          // cupos simultáneos; 0 = cerrada

    public string Horario => $"{HoraInicio:hh\\:mm} – {HoraFin:hh\\:mm}";
    public string Descripcion => $"{DiasSemana.Nombre(DiaSemana)} {Horario}";
}

// ------------------------------------------------------------
// Una excepción de capacidad en una fecha
// ------------------------------------------------------------
public class ExcepcionItem
{
    public int IdExcepcion { get; set; }
    public DateTime Fecha { get; set; }
    public string Franja { get; set; } = "";    // Ej.: 14:00 – 16:00
    public int CapacidadNormal { get; set; }
    public int Capacidad { get; set; }          // 0 = cerrada ese día
    public string Motivo { get; set; } = "";
}

// ------------------------------------------------------------
// Formularios
// ------------------------------------------------------------
public class NuevaFranjaForm
{
    public int DiaSemana { get; set; }
    public TimeSpan? HoraInicio { get; set; }
    public TimeSpan? HoraFin { get; set; }
    public int Capacidad { get; set; }
}

public class NuevaExcepcionForm
{
    public DateTime? Fecha { get; set; }
    public int IdFranjaHoraria { get; set; }
    public int Capacidad { get; set; }
    public string? Motivo { get; set; }
}

// ------------------------------------------------------------
// Nombres de los días (ISO: lunes = 1)
// ------------------------------------------------------------
public static class DiasSemana
{
    private static readonly string[] Nombres = ["", "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo"];

    public static string Nombre(int dia) => dia is >= 1 and <= 7 ? Nombres[dia] : "";
    public static string Corto(int dia) => Nombre(dia)[..3];
    public static int DeFecha(DateTime fecha) => fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek;
}
