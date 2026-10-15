// ============================================================
// DespachoServiceFake
// Despachos desde DatosPrueba (AutorizacionRetiros + detalle +
// ConstanciaEntregas + detalle), con la misma consulta que hará
// el backend real.
// ============================================================

using PortalAutoatencion.Web.Models.Despachos;
using static PortalAutoatencion.Web.Services.Fake.DatosPrueba;

namespace PortalAutoatencion.Web.Services.Fake;

public class DespachoServiceFake : IDespachoService
{
    // ------------------------------------------------------------
    // Lista de despachos del cliente (más recientes primero)
    // ------------------------------------------------------------
    public Task<List<AutorizacionRetiroItem>> ObtenerDespachosAsync(int idCliente, DespachosFiltro? filtro = null)
    {
        IEnumerable<AutorizacionRetiroItem> despachos = Autorizaciones
            .Where(a => a.IdCliente == idCliente)        // segregación por depositante
            .Select(a => Cabecera(a, Lineas(a.IdAutorizacionRetiro)));

        if (filtro is not null)
        {
            // Búsqueda por autorización, producto, lote o guía
            if (!string.IsNullOrWhiteSpace(filtro.Buscar))
            {
                var texto = filtro.Buscar.Trim();
                despachos = despachos.Where(a =>
                    a.NumeroAutorizacion.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                    a.DetalleTexto.Contains(texto, StringComparison.OrdinalIgnoreCase));
            }

            // Rango de fechas y estado
            if (filtro.Desde is not null) despachos = despachos.Where(a => a.FechaAutorizacion.Date >= filtro.Desde.Value.Date);
            if (filtro.Hasta is not null) despachos = despachos.Where(a => a.FechaAutorizacion.Date <= filtro.Hasta.Value.Date);
            if (!string.IsNullOrEmpty(filtro.Estado)) despachos = despachos.Where(a => a.Estado == filtro.Estado);
        }

        return Task.FromResult(despachos.OrderByDescending(a => a.FechaAutorizacion).ToList());
    }

    // ------------------------------------------------------------
    // Detalle: el filtro por cliente evita ver despachos ajenos
    // ------------------------------------------------------------
    public Task<DespachoDetalleViewModel?> ObtenerDetalleAsync(int idCliente, int idAutorizacionRetiro)
    {
        var autorizacion = Autorizaciones.FirstOrDefault(a =>
            a.IdCliente == idCliente && a.IdAutorizacionRetiro == idAutorizacionRetiro);
        if (autorizacion is null)
        {
            return Task.FromResult<DespachoDetalleViewModel?>(null);
        }

        var lineas = Lineas(autorizacion.IdAutorizacionRetiro);
        var constancia = Constancias.FirstOrDefault(c => c.IdAutorizacionRetiro == autorizacion.IdAutorizacionRetiro);

        return Task.FromResult<DespachoDetalleViewModel?>(new DespachoDetalleViewModel
        {
            Autorizacion = Cabecera(autorizacion, lineas),
            NumeroConstancia = constancia?.Correlativo,
            FechaConstancia = constancia?.FechaConstancia,
            Lineas = lineas,
        });
    }

    // --- Líneas autorizadas con lo entregado (JOIN de 5 tablas) ---
    private static List<DetalleRetiroItem> Lineas(int idAutorizacionRetiro) =>
        (from da in DetAutorizaciones
         join d in DetOrdenesIngreso on da.IdDetOrdenIngreso equals d.IdDetOrdenIngreso
         join o in OrdenesIngreso on d.IdOrdenIngreso equals o.IdOrdenIngreso
         join p in Productos on d.IdProducto equals p.IdProducto
         where da.IdAutorizacionRetiro == idAutorizacionRetiro
         select new DetalleRetiroItem
         {
             CodigoProducto = p.Codigo,
             Producto = p.Descripcion,
             Lote = d.Lote,
             IdOrdenIngreso = o.IdOrdenIngreso,
             NumeroOrdenIngreso = o.Correlativo,
             SerieGuia = da.SerieGuia,
             NumeroGuia = da.NumeroGuia,
             CantidadBultos = da.CantidadBultos,
             BultosEntregados = DetConstancias
                 .Where(dc => dc.IdDetAutorizacionRetiro == da.IdDetAutorizacionRetiro)
                 .Sum(dc => dc.CantidadBultos),
             UnidadBulto = p.UnidadBulto,
         })
        .ToList();

    // --- Cabecera para la pantalla ---
    private static AutorizacionRetiroItem Cabecera(AutorizacionRetiro a, List<DetalleRetiroItem> lineas) =>
        new()
        {
            IdAutorizacionRetiro = a.IdAutorizacionRetiro,
            Correlativo = a.Correlativo,
            FechaAutorizacion = a.FechaAutorizacion,
            CantidadProductos = lineas.Count,
            TotalBultos = lineas.Sum(l => l.CantidadBultos),
            TotalEntregados = lineas.Sum(l => l.BultosEntregados),
            TieneConstancia = Constancias.Any(c => c.IdAutorizacionRetiro == a.IdAutorizacionRetiro),
            DetalleTexto = string.Join(" ", lineas.Select(l => $"{l.Producto} {l.CodigoProducto} {l.Lote} {l.GuiaRemision}")),
        };
}
