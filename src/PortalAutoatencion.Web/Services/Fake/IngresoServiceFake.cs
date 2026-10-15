// ============================================================
// IngresoServiceFake
// Órdenes de ingreso desde DatosPrueba (OrdenIngresos +
// DetOrdenIngresos + Productos), con la misma consulta que hará
// el backend real.
// ============================================================

using PortalAutoatencion.Web.Models.Ingresos;
using static PortalAutoatencion.Web.Services.Fake.DatosPrueba;

namespace PortalAutoatencion.Web.Services.Fake;

public class IngresoServiceFake : IIngresoService
{
    // ------------------------------------------------------------
    // Lista de órdenes del cliente (más recientes primero)
    // ------------------------------------------------------------
    public Task<List<OrdenIngresoItem>> ObtenerOrdenesAsync(int idCliente, IngresosFiltro? filtro = null)
    {
        IEnumerable<OrdenIngresoItem> ordenes = OrdenesIngreso
            .Where(o => o.IdCliente == idCliente)        // segregación por depositante
            .Select(Cabecera);

        if (filtro is not null)
        {
            // Búsqueda por número de orden, mercadería o producto
            if (!string.IsNullOrWhiteSpace(filtro.Buscar))
            {
                var texto = filtro.Buscar.Trim();
                ordenes = ordenes.Where(o =>
                    o.NumeroOrden.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                    o.DescripcionMercaderia.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                    o.ProductosTexto.Contains(texto, StringComparison.OrdinalIgnoreCase));
            }

            // Rango de fechas (incluye el día "hasta" completo)
            if (filtro.Desde is not null) ordenes = ordenes.Where(o => o.FechaIngreso.Date >= filtro.Desde.Value.Date);
            if (filtro.Hasta is not null) ordenes = ordenes.Where(o => o.FechaIngreso.Date <= filtro.Hasta.Value.Date);

            // Tipo de ingreso
            if (filtro.Tipo == "Aduanero") ordenes = ordenes.Where(o => o.EsAduanero);
            else if (filtro.Tipo == "Nacionalizado") ordenes = ordenes.Where(o => !o.EsAduanero);
        }

        return Task.FromResult(ordenes.OrderByDescending(o => o.FechaIngreso).ToList());
    }

    // ------------------------------------------------------------
    // Detalle: el filtro por cliente evita ver órdenes ajenas
    // ------------------------------------------------------------
    public Task<OrdenIngresoDetalleViewModel?> ObtenerDetalleAsync(int idCliente, int idOrdenIngreso)
    {
        var orden = OrdenesIngreso.FirstOrDefault(o => o.IdCliente == idCliente && o.IdOrdenIngreso == idOrdenIngreso);
        if (orden is null)
        {
            return Task.FromResult<OrdenIngresoDetalleViewModel?>(null);
        }

        return Task.FromResult<OrdenIngresoDetalleViewModel?>(new OrdenIngresoDetalleViewModel
        {
            Orden = Cabecera(orden),
            Lineas = Lineas(orden.IdOrdenIngreso)
                .Select(x => new DetalleIngresoItem
                {
                    CodigoProducto = x.Producto.Codigo,
                    Producto = x.Producto.Descripcion,
                    Lote = x.Detalle.Lote,
                    FechaVencimiento = x.Detalle.FechaVencimiento,
                    CantidadBultos = x.Detalle.CantidadBulto,
                    UnidadBulto = x.Producto.UnidadBulto,
                })
                .ToList(),
        });
    }

    // --- Líneas de una orden con su producto (JOIN DetOrdenIngresos + Productos) ---
    private static IEnumerable<(DetOrdenIngreso Detalle, Producto Producto)> Lineas(int idOrdenIngreso) =>
        from d in DetOrdenesIngreso
        join p in Productos on d.IdProducto equals p.IdProducto
        where d.IdOrdenIngreso == idOrdenIngreso
        select (d, p);

    // --- Cabecera para la pantalla ---
    private static OrdenIngresoItem Cabecera(OrdenIngreso o)
    {
        var lineas = Lineas(o.IdOrdenIngreso).ToList();
        return new OrdenIngresoItem
        {
            IdOrdenIngreso = o.IdOrdenIngreso,
            Correlativo = o.Correlativo,
            FechaIngreso = o.FechaIngreso,
            EsAduanero = o.IsAduanero,
            FechaVencimientoRegimen = o.FechaVencimientoRegimen,
            DescripcionMercaderia = o.DescripcionMercaderia ?? "",
            CantidadProductos = lineas.Count,
            TotalBultos = lineas.Sum(l => l.Detalle.CantidadBulto),
            ProductosTexto = string.Join(" ", lineas.Select(l => $"{l.Producto.Descripcion} {l.Producto.Codigo} {l.Detalle.Lote}")),
        };
    }
}
