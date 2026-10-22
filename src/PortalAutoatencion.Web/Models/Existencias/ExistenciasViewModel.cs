// ============================================================
// ExistenciasViewModel
// Datos de la pantalla de existencias del cliente:
// filtros, resumen y lista de ÓRDENES DE INGRESO con su plazo
// aduanero; dentro de cada orden, sus productos con saldo.
// El servicio devuelve una fila por lote (DetOrdenIngresos) y la
// pantalla las agrupa por orden: el vencimiento aduanero es de la
// orden, así no se repite en cada producto (observación de la asesora).
// Saldo = bultos ingresados − bultos entregados.
// ============================================================

namespace PortalAutoatencion.Web.Models.Existencias;

public class ExistenciasViewModel
{
    // --- Filtros elegidos por el usuario ---
    public ExistenciasFiltro Filtro { get; set; } = new();

    // --- Resumen (sobre todas las órdenes, sin filtrar) ---
    public int TotalOrdenes { get; set; }
    public int OrdenesPorVencer { get; set; }
    public int OrdenesVencidas { get; set; }

    // --- Resultado: una fila por orden de ingreso ---
    public List<OrdenExistencia> Ordenes { get; set; } = [];

    // Con texto buscado, las órdenes se muestran abiertas para ver qué producto coincidió
    public bool AbrirDetalle => !string.IsNullOrWhiteSpace(Filtro.Buscar);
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
// Una orden de ingreso con saldo: cabecera + sus productos
// ------------------------------------------------------------
public class OrdenExistencia
{
    public int IdOrdenIngreso { get; set; }
    public string NumeroOrdenIngreso { get; set; } = "";
    public DateTime FechaIngreso { get; set; }
    public bool EsAduanero { get; set; }
    public DateTime? FechaVencimientoRegimen { get; set; }
    public DateTime? FechaUltimaAlerta { get; set; }
    public int? DiasUltimaAlerta { get; set; }
    public List<ExistenciaItem> Productos { get; set; } = [];

    // Totales de la orden
    public decimal SaldoTotal => Productos.Sum(p => p.SaldoBultos);

    // Plazo aduanero: uno solo por orden
    public int? DiasRestantes => FechaVencimientoRegimen is null
        ? null
        : (FechaVencimientoRegimen.Value.Date - DateTime.Today).Days;

    public string Estado => DiasRestantes is null
        ? EstadoAduanero.Nacionalizado
        : EstadoAduanero.SegunDias(DiasRestantes.Value);

    // Agrupa las filas por lote en órdenes, las más urgentes primero
    public static List<OrdenExistencia> Agrupar(IEnumerable<ExistenciaItem> lotes) =>
        lotes
            .GroupBy(l => l.IdOrdenIngreso)
            .Select(g =>
            {
                var primero = g.First();   // los datos de la orden son iguales en todos sus lotes
                return new OrdenExistencia
                {
                    IdOrdenIngreso = g.Key,
                    NumeroOrdenIngreso = primero.NumeroOrdenIngreso,
                    FechaIngreso = primero.FechaIngreso,
                    EsAduanero = primero.EsAduanero,
                    FechaVencimientoRegimen = primero.FechaVencimientoRegimen,
                    FechaUltimaAlerta = g.Max(l => l.FechaUltimaAlerta),
                    DiasUltimaAlerta = g.OrderByDescending(l => l.FechaUltimaAlerta).First().DiasUltimaAlerta,
                    Productos = g.OrderBy(l => l.Producto).ToList()
                };
            })
            .OrderBy(o => o.DiasRestantes ?? int.MaxValue)
            .ThenBy(o => o.FechaIngreso)
            .ToList();
}

// ------------------------------------------------------------
// Un producto (lote) de una orden con saldo — lo que entrega el servicio
// ------------------------------------------------------------
public class ExistenciaItem
{
    public int IdDetOrdenIngreso { get; set; }            // identifica el lote
    public int IdOrdenIngreso { get; set; }               // orden a la que pertenece
    public string CodigoProducto { get; set; } = "";      // Productos.Codigo
    public string Producto { get; set; } = "";            // Productos.Descripcion
    public string? Lote { get; set; }                     // DetOrdenIngresos.Lote (opcional)
    public DateTime? FechaVencimientoProducto { get; set; } // DetOrdenIngresos.FechaVencimiento (no es el de aduana)
    public string NumeroOrdenIngreso { get; set; } = "";  // OrdenIngresos.Correlativo
    public DateTime FechaIngreso { get; set; }            // OrdenIngresos.FechaIngreso
    public decimal SaldoBultos { get; set; }
    public string UnidadBulto { get; set; } = "";         // Productos.UnidadBulto (CAJ, SAC, PAL...)

    // --- Plazo aduanero (dato de la orden: depósito aduanero) ---
    public bool EsAduanero { get; set; }                  // OrdenIngresos.IsAduanero
    public DateTime? FechaVencimientoRegimen { get; set; } // OrdenIngresos.FechaVencimientoRegimen

    // --- Última alerta de vencimiento enviada (AlertaVencimientoAduanero) ---
    public DateTime? FechaUltimaAlerta { get; set; }
    public int? DiasUltimaAlerta { get; set; }            // umbral de la regla: 30, 15 o 7 días

    // Calculados: días que faltan y estado (los usan los filtros del servicio)
    public int? DiasRestantes => FechaVencimientoRegimen is null
        ? null
        : (FechaVencimientoRegimen.Value.Date - DateTime.Today).Days;

    public string Estado => DiasRestantes is null
        ? EstadoAduanero.Nacionalizado
        : EstadoAduanero.SegunDias(DiasRestantes.Value);
}
