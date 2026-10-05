// ============================================================
// ExistenciasViewModel
// Datos de la pantalla de existencias del cliente:
// filtros, resumen y lista de productos con su plazo aduanero.
// ============================================================

namespace PortalAutoatencion.Web.Models.Existencias;

public class ExistenciasViewModel
{
    // --- Filtros elegidos por el usuario ---
    public ExistenciasFiltro Filtro { get; set; } = new();

    // --- Resumen (sobre todas las existencias, sin filtrar) ---
    public int TotalLotes { get; set; }
    public int LotesPorVencer { get; set; }
    public int LotesVencidos { get; set; }

    // --- Resultado ---
    public List<ExistenciaItem> Items { get; set; } = [];
}

// ------------------------------------------------------------
// Filtros (llegan por la URL: /Existencias?buscar=...&estado=...)
// ------------------------------------------------------------
public class ExistenciasFiltro
{
    public string? Buscar { get; set; }   // producto, código o lote
    public string? Estado { get; set; }   // En Plazo, Por Vencer, Vencido
    public string? Tipo { get; set; }     // Aduanero, Nacionalizado
}

// ------------------------------------------------------------
// Una fila: producto de una orden de ingreso con su saldo
// ------------------------------------------------------------
public class ExistenciaItem
{
    public string CodigoProducto { get; set; } = "";
    public string Producto { get; set; } = "";
    public string? NumeroLote { get; set; }          // no todos tienen lote
    public string NumeroOrdenIngreso { get; set; } = "";
    public DateTime FechaIngreso { get; set; }
    public decimal Saldo { get; set; }
    public string UnidadMedida { get; set; } = "";

    // --- Plazo aduanero (solo si la mercadería está en depósito aduanero) ---
    public bool EsAduanero { get; set; }
    public DateTime? FechaVencimientoAduanero { get; set; }

    // Calculados: días que faltan y estado
    public int? DiasRestantes => FechaVencimientoAduanero is null
        ? null
        : (FechaVencimientoAduanero.Value.Date - DateTime.Today).Days;

    public string Estado => DiasRestantes is null
        ? EstadoAduanero.Nacionalizado
        : EstadoAduanero.SegunDias(DiasRestantes.Value);
}
