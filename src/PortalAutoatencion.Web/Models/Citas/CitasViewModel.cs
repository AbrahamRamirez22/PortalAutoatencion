// ============================================================
// CitasViewModel
// Citas de atención en muelle (OE4): el cliente las solicita
// y Operaciones las aprueba, rechaza o marca como atendidas.
// Tablas: Cita, FranjaHoraria, ExcepcionFranjaHoraria.
// ============================================================

using System.ComponentModel.DataAnnotations;
using PortalAutoatencion.Web.Models.Usuarios;

namespace PortalAutoatencion.Web.Models.Citas;

// ------------------------------------------------------------
// Estados de una cita (CHECK de la tabla Cita)
// ------------------------------------------------------------
public static class EstadoCita
{
    public const string Pendiente = "Pendiente";   // la pidió el cliente; falta revisar
    public const string Aprobada = "Aprobada";
    public const string Rechazada = "Rechazada";   // siempre con motivo
    public const string Atendida = "Atendida";
    public const string Cancelada = "Cancelada";   // la anuló el cliente
    public const string NoAsistio = "NoAsistio";

    // Estados que ocupan cupo en la franja
    public static readonly string[] OcupanCupo = [Pendiente, Aprobada, Atendida];

    public static string Nombre(string estado) => estado == NoAsistio ? "No asistió" : estado;

    public static string ClaseCss(string estado) => estado switch
    {
        Aprobada => "tipo-aduanero",
        Atendida => "estado-en-plazo",
        Pendiente => "estado-por-vencer",
        Rechazada or NoAsistio => "estado-vencido",
        _ => "estado-cerrado"
    };
}

// ------------------------------------------------------------
// Canal por el que se pidió la cita (CHECK de Cita.Canal).
// El PCL del OE4 mide cuántas llegan por el Portal frente al total.
// ------------------------------------------------------------
public static class CanalCita
{
    public const string Portal = "Portal";       // la pidió el cliente desde el portal
    public const string Correo = "Correo";       // la registró Operaciones
    public const string WhatsApp = "WhatsApp";   // la registró Operaciones

    // Los que registra Operaciones en nombre del cliente
    public static readonly string[] Externos = [Correo, WhatsApp];

    public static string Icono(string canal) => canal switch
    {
        Correo => "bi-envelope",
        WhatsApp => "bi-whatsapp",
        _ => "bi-globe",
    };
}

// ------------------------------------------------------------
// Una cita en las listas
// ------------------------------------------------------------
public class CitaFila
{
    public int IdCita { get; set; }
    public string Codigo { get; set; } = "";             // Ej.: CIT-00000004
    public string NombreCliente { get; set; } = "";
    public DateTime Fecha { get; set; }
    public TimeSpan HoraInicio { get; set; }
    public TimeSpan HoraFin { get; set; }
    public string TipoOperacion { get; set; } = "";
    public string Canal { get; set; } = "";
    public string PlacaVehiculo { get; set; } = "";
    public string NombreConductor { get; set; } = "";
    public string LicenciaConductor { get; set; } = "";
    public string NombreEmpresaTransporte { get; set; } = "";
    public string Estado { get; set; } = "";
    public string? MotivoRechazo { get; set; }

    public string Horario => $"{HoraInicio:hh\\:mm} – {HoraFin:hh\\:mm}";

    // --- Qué acciones se pueden hacer según el estado (hora oficial de Perú) ---
    public bool EsFutura => Fecha.Date > HoraPeru.Hoy
                         || (Fecha.Date == HoraPeru.Hoy && HoraInicio > HoraPeru.Ahora.TimeOfDay);
    public bool PuedeCancelar => (Estado == EstadoCita.Pendiente || Estado == EstadoCita.Aprobada) && EsFutura;
    public bool PuedeRevisar => Estado == EstadoCita.Pendiente;                          // aprobar / rechazar
    public bool PuedeAtender => Estado == EstadoCita.Aprobada && Fecha.Date <= HoraPeru.Hoy; // el día de la cita
}

// ------------------------------------------------------------
// Filtros (llegan por la URL)
// ------------------------------------------------------------
public class CitasFiltro
{
    public string? Buscar { get; set; }     // código, placa o cliente
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public string? Estado { get; set; }
}

// ------------------------------------------------------------
// Pantalla del cliente: "Mis citas"
// ------------------------------------------------------------
public class MisCitasViewModel
{
    public CitasFiltro Filtro { get; set; } = new();
    public List<CitaFila> Items { get; set; } = [];
}

// ------------------------------------------------------------
// Pantalla de Operaciones: "Gestionar citas"
// ------------------------------------------------------------
public class GestionCitasViewModel
{
    public CitasFiltro Filtro { get; set; } = new();
    public List<CitaFila> Items { get; set; } = [];
    public bool EsAdministrador { get; set; }   // solo el admin aprueba o rechaza

    // --- Resumen ---
    public int PorRevisar { get; set; }
    public int PorAtenderHoy { get; set; }
    public int AtendidasHoy { get; set; }
}

// ------------------------------------------------------------
// Franja de un día con sus cupos libres
// ------------------------------------------------------------
public class FranjaDisponible
{
    public int IdFranjaHoraria { get; set; }
    public TimeSpan HoraInicio { get; set; }
    public TimeSpan HoraFin { get; set; }
    public int Capacidad { get; set; }        // de la franja o de la excepción de ese día
    public int Ocupados { get; set; }
    public string? Motivo { get; set; }       // por qué está cerrada (excepción)
    public bool YaPaso { get; set; }          // hoy, y la hora ya empezó

    public int Disponibles => Math.Max(0, Capacidad - Ocupados);
    public bool SePuedeElegir => Disponibles > 0 && !YaPaso;
    public string Horario => $"{HoraInicio:hh\\:mm} – {HoraFin:hh\\:mm}";
}

// ------------------------------------------------------------
// Formulario "Solicitar cita"
// ------------------------------------------------------------
public class NuevaCitaViewModel
{
    public const int DiasMaximos = 30;   // se puede reservar hasta 30 días adelante

    [Required(ErrorMessage = "Elige el día.")]
    [DataType(DataType.Date)]
    [Display(Name = "Día")]
    public DateTime? Fecha { get; set; }

    [Required(ErrorMessage = "Elige una franja horaria.")]
    [Display(Name = "Franja horaria")]
    public int? IdFranjaHoraria { get; set; }

    [Required(ErrorMessage = "Elige el tipo de operación.")]
    [Display(Name = "Operación")]
    public string? TipoOperacion { get; set; }

    [Required(ErrorMessage = "Ingresa la placa.")]
    [RegularExpression(@"^[A-Za-z0-9]{3}-?[A-Za-z0-9]{3}$", ErrorMessage = "Formato de placa: ABC-123.")]
    [Display(Name = "Placa del vehículo")]
    public string? PlacaVehiculo { get; set; }

    [Required(ErrorMessage = "Ingresa el nombre del conductor.")]
    [StringLength(150)]
    [Display(Name = "Conductor")]
    public string? NombreConductor { get; set; }

    [Required(ErrorMessage = "Ingresa la licencia.")]
    [StringLength(20)]
    [Display(Name = "Licencia de conducir")]
    public string? LicenciaConductor { get; set; }

    [Required(ErrorMessage = "Ingresa la empresa de transporte.")]
    [StringLength(150)]
    [Display(Name = "Empresa de transporte")]
    public string? NombreEmpresaTransporte { get; set; }

    // Canal de la solicitud: el cliente siempre usa "Portal" (lo fija el controlador);
    // Operaciones elige Correo o WhatsApp al registrar una cita que llegó por esa vía.
    public string Canal { get; set; } = CanalCita.Portal;

    // --- Para pintar la pantalla (no se envían) ---
    public List<FranjaDisponible> Franjas { get; set; } = [];

    // Las que registra Operaciones ya quedan aprobadas (la revisión la hizo quien la registra)
    public bool EsExterna => Canal != CanalCita.Portal;

    // Placa normalizada: mayúsculas y con guion (ABC123 → ABC-123)
    public string PlacaNormalizada()
    {
        var p = (PlacaVehiculo ?? "").Trim().ToUpperInvariant().Replace("-", "");
        return p.Length == 6 ? $"{p[..3]}-{p[3..]}" : p;
    }
}

// ------------------------------------------------------------
// Formulario "Registrar cita por correo o WhatsApp" (Administrador)
// Mismos datos que la solicitud del cliente + el cliente y el canal.
// ------------------------------------------------------------
public class RegistrarCitaViewModel : NuevaCitaViewModel
{
    [Required(ErrorMessage = "Elige el cliente.")]
    [Display(Name = "Cliente")]
    public int? IdCliente { get; set; }

    // --- Para pintar la pantalla (no se envía) ---
    public List<EmpresaItem> Clientes { get; set; } = [];
}