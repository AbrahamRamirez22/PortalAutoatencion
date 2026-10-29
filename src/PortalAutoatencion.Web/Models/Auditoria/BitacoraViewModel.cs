// ============================================================
// BitacoraViewModel
// Auditoría del portal (tabla Bitacora): quién hizo qué, cuándo,
// desde qué IP y con qué resultado. Solo lectura.
// También es la fuente de los indicadores (ej. PA del OE2).
// ============================================================

namespace PortalAutoatencion.Web.Models.Auditoria;

public class BitacoraViewModel
{
    public FiltroBitacora Filtro { get; set; } = new();
    public List<BitacoraItem> Items { get; set; } = [];
    public List<string> Modulos { get; set; } = [];

    // Resumen de lo filtrado
    public int Exitosos => Items.Count(i => i.Resultado == ResultadoBitacora.Exito);
    public int Fallidos => Items.Count(i => i.Resultado == ResultadoBitacora.Fallido);
    public int Usuarios => Items.Select(i => i.Usuario).Distinct().Count();
}

public class FiltroBitacora
{
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public string? Modulo { get; set; }
    public string? Resultado { get; set; }
    public string? Buscar { get; set; }             // usuario, acción o detalle
}

public class BitacoraItem
{
    public long IdBitacora { get; set; }
    public DateTime FechaHora { get; set; }
    public string Usuario { get; set; } = "";       // correo, o el correo intentado si el login falló
    public string Modulo { get; set; } = "";
    public string Accion { get; set; } = "";
    public string Resultado { get; set; } = "";
    public string DireccionIp { get; set; } = "";
    public string? Detalle { get; set; }
}

// Valores de la columna Resultado
public static class ResultadoBitacora
{
    public const string Exito = "Exitoso";   // igual que el CHECK de la BD (Exitoso / Fallido)
    public const string Fallido = "Fallido";

    public static string Nombre(string resultado) => resultado == Exito ? "Éxito" : "Fallido";
    public static string ClaseCss(string resultado) => resultado == Exito ? "estado-en-plazo" : "estado-vencido";
}
