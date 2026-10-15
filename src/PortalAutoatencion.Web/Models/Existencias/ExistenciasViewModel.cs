// ============================================================
// ExistenciasViewModel
// Datos de la pantalla de existencias del cliente:
// filtros, resumen y lista de productos con su plazo aduanero.
// Una fila por lote (vista vw_ExistenciasPorLote de la BD):
// Saldo = bultos ingresados (DetOrdenIngresos)
//       − bultos entregados (DetConstanciaEntregas).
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
// Una fila: un lote (línea de una orden de ingreso) con saldo
// ------------------------------------------------------------
public class ExistenciaItem
{
    public int IdDetOrdenIngreso { get; set; }            // identifica el lote
    public int IdOrdenIngreso { get; set; }               // para abrir el detalle de la orden
    public string CodigoProducto { get; set; } = "";      // Productos.Codigo
    public string Producto { get; set; } = "";            // Productos.Descripcion
    public string? Lote { get; set; }                     // DetOrdenIngresos.Lote (opcional)
    public DateTime? FechaVencimientoProducto { get; set; } // DetOrdenIngresos.FechaVencimiento (no es el de aduana)
    public string NumeroOrdenIngreso { get; set; } = "";  // OrdenIngresos.Correlativo
    public DateTime FechaIngreso { get; set; }            // OrdenIngresos.FechaIngreso
    public decimal SaldoBultos { get; set; }
    public string UnidadBulto { get; set; } = "";         // Productos.UnidadBulto (CAJ, SAC, PAL...)

    // --- Plazo aduanero (solo si la mercadería está en depósito aduanero) ---
    public bool EsAduanero { get; set; }                  // OrdenIngresos.IsAduanero
    public DateTime? FechaVencimientoRegimen { get; set; } // OrdenIngresos.FechaVencimientoRegimen

    // --- Última alerta de vencimiento enviada (AlertaVencimientoAduanero) ---
    public DateTime? FechaUltimaAlerta { get; set; }
    public int? DiasUltimaAlerta { get; set; }            // umbral de la regla: 30, 15 o 7 días

    // Calculados: días que faltan y estado
    public int? DiasRestantes => FechaVencimientoRegimen is null
        ? null
        : (FechaVencimientoRegimen.Value.Date - DateTime.Today).Days;

    public string Estado => DiasRestantes is null
        ? EstadoAduanero.Nacionalizado
        : EstadoAduanero.SegunDias(DiasRestantes.Value);
}
