// ============================================================
// EstadoAduanero
// Estados del lote según su fecha de vencimiento aduanero
// (campo EstadoAduanero de Lote, Tabla 7).
// El plazo ya viene calculado del ERP: aquí solo se compara
// la fecha de vencimiento con la fecha de hoy.
// ============================================================

namespace PortalAutoatencion.Web.Models;

public static class EstadoAduanero
{
    public const string EnPlazo = "En Plazo";
    public const string PorVencer = "Por Vencer";
    public const string Vencido = "Vencido";
    public const string Abandono = "Abandono";
    public const string Cerrado = "Cerrado";

    // Mercadería nacionalizada: no tiene plazo aduanero
    public const string Nacionalizado = "Nacionalizado";

    // Provisional: días antes del vencimiento para marcar "Por Vencer".
    // Después saldrá de la tabla ReglaPlazo.
    public const int DiasAlerta = 30;

    // --- Estado según los días que faltan ---
    public static string SegunDias(int diasRestantes) => diasRestantes switch
    {
        < 0 => Vencido,
        <= DiasAlerta => PorVencer,
        _ => EnPlazo,
    };

    // --- Clase CSS para pintar el estado (colores en site.css) ---
    public static string ClaseCss(string estado) => estado switch
    {
        EnPlazo => "estado-en-plazo",
        PorVencer => "estado-por-vencer",
        Vencido => "estado-vencido",
        Abandono => "estado-abandono",
        _ => "estado-cerrado",
    };
}
