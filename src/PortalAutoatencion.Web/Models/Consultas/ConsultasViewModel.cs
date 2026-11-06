// ============================================================
// ConsultasViewModel
// Registro de consultas tradicionales (OE2): cuando un cliente
// pregunta por correo o WhatsApp en vez de usar el portal,
// el personal lo anota aquí.
// Sirve para medir cuánto se usa todavía la atención tradicional
// (indicador PA: consultas resueltas en el portal).
// Tabla: SolicitudConsultaTradicional.
// ============================================================

namespace PortalAutoatencion.Web.Models.Consultas;

public class ConsultasViewModel
{
    public FiltroConsultas Filtro { get; set; } = new();
    public List<ConsultaItem> Items { get; set; } = [];
    public List<ClienteConsulta> Clientes { get; set; } = [];

    // Resumen del periodo: las tarjetas por canal no se filtran por canal,
    // así siempre muestran cuántas hubo en cada uno
    public int Total => Items.Count;
    public Dictionary<string, int> ConteoPorCanal { get; set; } = [];
    public int PorCanal(string canal) => ConteoPorCanal.GetValueOrDefault(canal);

    // Temas más consultados del periodo (para ver qué falta llevar al portal)
    public List<(string Tipo, int Cantidad)> PorTipo =>
        Items.GroupBy(i => i.TipoConsulta)
             .Select(g => (Tipo: g.Key, Cantidad: g.Count()))
             .OrderByDescending(t => t.Cantidad)
             .ToList();

    public bool HayFiltros => Filtro.IdCliente is not null || !string.IsNullOrEmpty(Filtro.Canal) || !string.IsNullOrEmpty(Filtro.Tipo);
}

public class FiltroConsultas
{
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public int? IdCliente { get; set; }
    public string? Canal { get; set; }
    public string? Tipo { get; set; }
}

public record ClienteConsulta(int IdCliente, string Nombre);

public class ConsultaItem
{
    public int IdSolicitud { get; set; }
    public DateTime FechaSolicitud { get; set; }      // cuándo consultó el cliente
    public int IdCliente { get; set; }
    public string Cliente { get; set; } = "";
    public string Canal { get; set; } = "";
    public string TipoConsulta { get; set; } = "";
    public string RegistradoPor { get; set; } = "";   // usuario que la anotó
}
 
public class NuevaConsultaForm
{
    public DateTime? FechaSolicitud { get; set; }
    public int IdCliente { get; set; }
    public string? Canal { get; set; }
    public string? TipoConsulta { get; set; }
}

// ------------------------------------------------------------
// Valores fijos: los mismos del CHECK de la BD
// (SolicitudConsultaTradicional.Canal y .TipoConsulta).
// Se guarda el valor de la BD; en pantalla se muestra Nombre().
// ------------------------------------------------------------
public static class CanalConsulta
{
    public const string Correo = "Correo";
    public const string WhatsApp = "WhatsApp";

    public static readonly string[] Todos = [Correo, WhatsApp];

    public static string Nombre(string canal) => canal;

    public static string Icono(string canal) => canal switch
    {
        Correo => "bi-envelope",
        WhatsApp => "bi-whatsapp",
        _ => "bi-chat"
    };
}

public static class TiposConsulta
{
    public const string Existencias = "Existencias";
    public const string Permanencia = "Permanencia";
    public const string Ingresos = "Ingresos";
    public const string Despachos = "Despachos";
    public const string Facturacion = "Facturacion";
    public const string EstadoCuenta = "EstadoCuenta";
    public const string Otros = "Otros";

    public static readonly string[] Todos =
        [Existencias, Permanencia, Ingresos, Despachos, Facturacion, EstadoCuenta, Otros];

    // Nombre para mostrar (el valor de la BD no lleva tildes ni espacios)
    public static string Nombre(string tipo) => tipo switch
    {
        Permanencia => "Plazo aduanero",
        Facturacion => "Facturas",
        EstadoCuenta => "Estado de cuenta",
        _ => tipo
    };
}
