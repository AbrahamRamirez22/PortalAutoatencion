// ============================================================
// IngresosViewModel
// Datos de la consulta de ingresos del cliente (EDT 3.2).
// Un ingreso = una orden de ingreso (cabecera) con su detalle
// de productos (OrdenIngresos / DetOrdenIngresos de la BD).
// ============================================================

namespace PortalAutoatencion.Web.Models.Ingresos;

// ------------------------------------------------------------
// Pantalla de lista
// ------------------------------------------------------------
public class IngresosViewModel
{
    public IngresosFiltro Filtro { get; set; } = new();
    public List<OrdenIngresoItem> Items { get; set; } = [];

    // Totales del resultado filtrado
    public int TotalOrdenes => Items.Count;
    public decimal TotalBultos => Items.Sum(i => i.TotalBultos);
}

// ------------------------------------------------------------
// Filtros (llegan por la URL)
// ------------------------------------------------------------
public class IngresosFiltro
{
    public string? Buscar { get; set; }     // N° de orden, mercadería o producto
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public string? Tipo { get; set; }       // Aduanero, Nacionalizado
}

// ------------------------------------------------------------
// Cabecera de una orden de ingreso
// ------------------------------------------------------------
public class OrdenIngresoItem
{
    public int IdOrdenIngreso { get; set; }
    public string Correlativo { get; set; } = "";         // ya viene armado. Ej.: OI-2025-00101
    public DateTime FechaIngreso { get; set; }
    public bool EsAduanero { get; set; }
    public DateTime? FechaVencimientoRegimen { get; set; } // solo depósito aduanero
    public string DescripcionMercaderia { get; set; } = "";
    public int CantidadProductos { get; set; }
    public decimal TotalBultos { get; set; }

    // Número que ve el cliente
    public string NumeroOrden => Correlativo;

    // Plazo aduanero: días que faltan y estado (null si es nacionalizado)
    public int? DiasRestantes => FechaVencimientoRegimen is null
        ? null
        : (FechaVencimientoRegimen.Value.Date - DateTime.Today).Days;

    public string Estado => DiasRestantes is null
        ? EstadoAduanero.Nacionalizado
        : EstadoAduanero.SegunDias(DiasRestantes.Value);

    // Usado por la búsqueda: nombres de los productos del detalle
    public string ProductosTexto { get; set; } = "";
}

// ------------------------------------------------------------
// Pantalla de detalle: cabecera + productos
// ------------------------------------------------------------
public class OrdenIngresoDetalleViewModel
{
    public OrdenIngresoItem Orden { get; set; } = new();
    public List<DetalleIngresoItem> Lineas { get; set; } = [];
}

public class DetalleIngresoItem
{
    public string CodigoProducto { get; set; } = "";  // Productos.Codigo
    public string Producto { get; set; } = "";        // Productos.Descripcion
    public string? Lote { get; set; }                 // opcional
    public DateTime? FechaVencimiento { get; set; }   // vencimiento del producto, opcional
    public decimal CantidadBultos { get; set; }       // DetOrdenIngresos.CantidadBulto
    public string UnidadBulto { get; set; } = "";     // Productos.UnidadBulto (CAJ, SAC, PAL...)
}
