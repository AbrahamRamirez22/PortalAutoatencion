// ============================================================
// TableroOperacionesViewModel
// Datos del tablero de los usuarios internos
// (Administrador de Operaciones y Operador de Almacén).
// ============================================================

namespace PortalAutoatencion.Web.Models.Tablero;

public class TableroOperacionesViewModel
{
    // --- Indicadores de los objetivos específicos (OE1 a OE4) ---
    public List<IndicadorItem> Indicadores { get; set; } = [];

    // --- Contadores ---
    public int ClientesActivos { get; set; }
    public int CitasPorAprobar { get; set; }
    public int LotesPorVencer { get; set; }   // cuenta órdenes de ingreso por vencer (mismo criterio que Existencias)

    // --- Citas pendientes de aprobación ---
    public List<CitaItem> CitasPendientes { get; set; } = [];
    // --- Periodo de medición de los indicadores ---
    public DateTime Desde { get; set; }
    public DateTime Hasta { get; set; }
}

// ------------------------------------------------------------
// Indicador con su valor actual y su meta
// ------------------------------------------------------------
public class IndicadorItem
{
    public string Codigo { get; set; } = "";      // PCR, PA, PCA, PCL
    public string Nombre { get; set; } = "";
    public decimal Valor { get; set; }             // porcentaje actual
    public decimal Meta { get; set; }              // porcentaje meta

    // true cuando no hay datos que dividir (denominador 0): la vista muestra "—" en lugar de 0 %
    public bool SinDatos { get; set; }
    public string Detalle { get; set; } = "";      // Ej.: "12 de 17"

    public bool CumpleMeta => !SinDatos && Valor >= Meta;

    // Porcentaje = numerador / denominador × 100 (redondeado a 1 decimal). Sin denominador: SinDatos.
    public static IndicadorItem Desde(string codigo, string nombre, decimal meta, int numerador, int denominador) => new()
    {
        Codigo = codigo,
        Nombre = nombre,
        Meta = meta,
        SinDatos = denominador <= 0,
        Valor = denominador <= 0 ? 0 : Math.Round((decimal)numerador / denominador * 100m, 1),
        Detalle = denominador <= 0 ? "Sin datos en el periodo" : $"{numerador} de {denominador}"
    };
}
