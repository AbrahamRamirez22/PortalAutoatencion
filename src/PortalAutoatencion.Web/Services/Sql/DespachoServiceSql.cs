using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models.Despachos;

namespace PortalAutoatencion.Web.Services.Sql
{
    public class DespachoServiceSql : IDespachoService
    {
        private PortalDbContext _db;
        public DespachoServiceSql(PortalDbContext db)
        {
            _db = db;
        }

        public async Task<List<AutorizacionRetiroItem>> ObtenerDespachosAsync(int idCliente, DespachosFiltro? filtro = null)
        {
            var query = _db.AutorizacionRetiros
                .AsNoTracking()
                .Where(a => a.IdCliente == idCliente);

            // ------------------------------------------------------------
            // Filtros que pueden ejecutarse directamente en SQL
            // ------------------------------------------------------------
            if (filtro is not null)
            {
                // Rango de fechas
                if (filtro.Desde.HasValue)
                {
                    var desde = filtro.Desde.Value.Date;
                    query = query.Where(a =>
                        a.FechaAutorizacion >= desde);
                }
                if (filtro.Hasta.HasValue)
                {
                    // Incluye todo el día seleccionado
                    var hasta = filtro.Hasta.Value.Date.AddDays(1);
                    query = query.Where(a =>
                        a.FechaAutorizacion < hasta);
                }

                // Búsqueda por autorización, producto, lote o guía
                if (!string.IsNullOrWhiteSpace(filtro.Buscar))
                {
                    var texto = filtro.Buscar.Trim();

                    query = query.Where(a =>
                        a.Correlativo.Contains(texto) ||

                        _db.DetAutorizacionRetiros.Any(d =>
                            d.IdAutorizacionRetiro == a.IdAutorizacionRetiro &&
                            (
                                d.IdDetOrdenIngresoNavigation.IdProductoNavigation.Codigo.Contains(texto) ||

                                d.IdDetOrdenIngresoNavigation.IdProductoNavigation.Descripcion.Contains(texto) ||

                                (d.IdDetOrdenIngresoNavigation.Lote != null && d.IdDetOrdenIngresoNavigation.Lote.Contains(texto)) ||

                                 (d.SerieGuia != null && d.SerieGuia.Contains(texto)) ||

                                (d.NumeroGuia != null && d.NumeroGuia.Contains(texto))
                            )
                        )
                    );
                }
            }
            // Obtener autorizaciones
            var autorizaciones = await query
                .OrderByDescending(a => a.FechaAutorizacion)
                .ToListAsync();

            if (autorizaciones.Count == 0)
                return new List<AutorizacionRetiroItem>();

            var idsAutorizaciones = autorizaciones
                .Select(a => a.IdAutorizacionRetiro)
                .ToList();

            // Obtener todos los detalles en una sola consulta
            var lineas = await _db.DetAutorizacionRetiros
                .AsNoTracking()
                .Where(x =>
                    idsAutorizaciones.Contains(x.IdAutorizacionRetiro))
                .Select(x => new
                {
                    x.IdAutorizacionRetiro,
                    Detalle = new DetalleRetiroItem
                    {
                        CodigoProducto = x.IdDetOrdenIngresoNavigation.IdProductoNavigation.Codigo,
                        Producto = x.IdDetOrdenIngresoNavigation.IdProductoNavigation.Descripcion,
                        Lote = x.IdDetOrdenIngresoNavigation.Lote,
                        IdOrdenIngreso = x.IdDetOrdenIngresoNavigation.IdOrdenIngreso,
                        NumeroOrdenIngreso = x.IdDetOrdenIngresoNavigation.IdOrdenIngresoNavigation.Correlativo,
                        SerieGuia = x.SerieGuia,
                        NumeroGuia = x.NumeroGuia,
                        CantidadBultos = x.CantidadBultos,
                        BultosEntregados = x.DetConstanciaEntregas
                            .Where(dc => dc.IdDetAutorizacionRetiro == x.IdDetAutorizacionRetiro)
                            .Sum(dc => dc.CantidadBultos),
                        UnidadBulto = x.IdDetOrdenIngresoNavigation.IdProductoNavigation.UnidadBulto
                    }
                })
                .ToListAsync();

            // Obtener autorizaciones que tienen constancia
            var idsConConstancia = await _db.ConstanciaEntregas
                .AsNoTracking()
                .Where(c => idsAutorizaciones.Contains(c.IdAutorizacionRetiro))
                .Select(c => c.IdAutorizacionRetiro)
                .Distinct()
                .ToListAsync();

            var conjuntoConstancias = idsConConstancia.ToHashSet();

            // Agrupar detalles por autorización
            var lineasPorAutorizacion = lineas
                .GroupBy(x => x.IdAutorizacionRetiro)
                .ToDictionary(g => g.Key, g => g.Select(x => x.Detalle).ToList()
                );

            // Construir los AutorizacionRetiroItem
            var despachos = autorizaciones
                .Select(a =>
                {
                    var detalle = lineasPorAutorizacion.TryGetValue(a.IdAutorizacionRetiro, out var lista)
                            ? lista
                            : new List<DetalleRetiroItem>();

                    return Cabecera(
                        a, detalle, conjuntoConstancias.Contains(a.IdAutorizacionRetiro)
                    );
                })
                .ToList();

            // ------------------------------------------------------------
            // Estado es una propiedad calculada de AutorizacionRetiroItem,
            // por lo que se filtra después de construir el objeto.
            // ------------------------------------------------------------
            if (filtro is not null &&
                !string.IsNullOrWhiteSpace(filtro.Estado))
            {
                var estado = filtro.Estado.Trim();

                despachos = despachos
                    .Where(a => a.Estado.Equals(estado, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            return despachos;
        }

        // ------------------------------------------------------------
        // Detalle del despacho
        // El IdCliente evita consultar despachos de otros clientes
        // ------------------------------------------------------------
        public async Task<DespachoDetalleViewModel?> ObtenerDetalleAsync(
            int idCliente,
            int idAutorizacionRetiro)
        {
            var autorizacion = await _db.AutorizacionRetiros
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.IdCliente == idCliente &&
                    a.IdAutorizacionRetiro == idAutorizacionRetiro);

            if (autorizacion is null)
                return null;

            var lineas = await ObtenerLineasAsync(idAutorizacionRetiro);

            var constancia = await _db.ConstanciaEntregas
                .AsNoTracking()
                .Where(c =>
                    c.IdAutorizacionRetiro == idAutorizacionRetiro)
                .Select(c => new
                {
                    c.Correlativo,
                    c.FechaConstancia
                })
                .FirstOrDefaultAsync();

            return new DespachoDetalleViewModel
            {
                Autorizacion = Cabecera(autorizacion, lineas, constancia is not null),
                NumeroConstancia = constancia?.Correlativo,
                FechaConstancia = constancia?.FechaConstancia,
                Lineas = lineas
            };
        }


        // ------------------------------------------------------------
        // Obtener líneas de una autorización
        // ------------------------------------------------------------
        private async Task<List<DetalleRetiroItem>> ObtenerLineasAsync(
            int idAutorizacionRetiro)
        {
            return await _db.DetAutorizacionRetiros
                .AsNoTracking()
                .Where(x => x.IdAutorizacionRetiro == idAutorizacionRetiro)
                .Select(x => new DetalleRetiroItem
                {
                    CodigoProducto = x.IdDetOrdenIngresoNavigation.IdProductoNavigation.Codigo,
                    Producto = x.IdDetOrdenIngresoNavigation.IdProductoNavigation.Descripcion,
                    Lote = x.IdDetOrdenIngresoNavigation.Lote,
                    IdOrdenIngreso = x.IdDetOrdenIngresoNavigation.IdOrdenIngreso,
                    NumeroOrdenIngreso = x.IdDetOrdenIngresoNavigation.IdOrdenIngresoNavigation.Correlativo,
                    SerieGuia = x.SerieGuia,
                    NumeroGuia = x.NumeroGuia,
                    CantidadBultos = x.CantidadBultos,
                    BultosEntregados = x.DetConstanciaEntregas
                        .Where(dc =>
                            dc.IdDetAutorizacionRetiro ==
                            x.IdDetAutorizacionRetiro)
                        .Sum(dc => dc.CantidadBultos),
                    UnidadBulto = x.IdDetOrdenIngresoNavigation.IdProductoNavigation.UnidadBulto
                })
                .ToListAsync();
        }


        // Construcción de cabecera
        // Ya no realiza consultas a la BD
        private static AutorizacionRetiroItem Cabecera(
            AutorizacionRetiro autorizacion,
            List<DetalleRetiroItem> lineas,
            bool tieneConstancia)
        {
            return new AutorizacionRetiroItem
            {
                IdAutorizacionRetiro = autorizacion.IdAutorizacionRetiro,
                Correlativo = autorizacion.Correlativo,
                FechaAutorizacion = autorizacion.FechaAutorizacion,
                CantidadProductos = lineas.Count,
                TotalBultos = lineas.Sum(l => l.CantidadBultos),
                TotalEntregados = lineas.Sum(l => l.BultosEntregados),
                TieneConstancia = tieneConstancia,
                DetalleTexto = string.Join(" ",
                    lineas.Select(l =>
                        $"{l.Producto} " +
                        $"{l.CodigoProducto} " +
                        $"{l.Lote} " +
                        $"{l.GuiaRemision}"
                    )
                )
            };
        }
        /*public async Task<List<AutorizacionRetiroItem>> ObtenerDespachosAsync(int idCliente, DespachosFiltro? filtro = null)
        {
    
            var autorizaciones = await _db.AutorizacionRetiros
                .AsNoTracking()
                .Where(x => x.IdCliente == idCliente)
                .ToListAsync();

            var despachos = autorizaciones
                .Select(a =>
                {
                    var lineas = Lineas(a.IdAutorizacionRetiro);
                    return Cabecera(a, lineas);
                })
                .ToList();

            if (filtro is not null)
            {
                // Búsqueda por autorización, producto, lote o guía
                if (!string.IsNullOrWhiteSpace(filtro.Buscar))
                {
                    var texto = filtro.Buscar.Trim();
                    despachos = despachos.Where(a =>
                        a.NumeroAutorizacion.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                        a.DetalleTexto.Contains(texto, StringComparison.OrdinalIgnoreCase)).ToList();
                }

                // Rango de fechas y estado
                if (filtro.Desde is not null) despachos = despachos.Where(a => a.FechaAutorizacion.Date >= filtro.Desde.Value.Date).ToList();
                if (filtro.Hasta is not null) despachos = despachos.Where(a => a.FechaAutorizacion.Date <= filtro.Hasta.Value.Date).ToList();
                if (!string.IsNullOrEmpty(filtro.Estado)) despachos = despachos.Where(a => a.Estado == filtro.Estado).ToList();
            }

            return await Task.FromResult(despachos.OrderByDescending(a => a.FechaAutorizacion).ToList());
        }

        // ------------------------------------------------------------
        // Detalle: el filtro por cliente evita ver despachos ajenos
        // ------------------------------------------------------------
        public async Task<DespachoDetalleViewModel?> ObtenerDetalleAsync(int idCliente, int idAutorizacionRetiro)
        {
            var autorizacion = _db.AutorizacionRetiros.FirstOrDefault(a =>
                a.IdCliente == idCliente && a.IdAutorizacionRetiro == idAutorizacionRetiro);
            if (autorizacion is null)
            {
                return await Task.FromResult<DespachoDetalleViewModel?>(null);
            }

            var lineas = Lineas(autorizacion.IdAutorizacionRetiro);
            var constancia = _db.ConstanciaEntregas.FirstOrDefault(c => c.IdAutorizacionRetiro == autorizacion.IdAutorizacionRetiro);

            return await Task.FromResult<DespachoDetalleViewModel?>(new DespachoDetalleViewModel
            {
                Autorizacion = Cabecera(autorizacion, lineas),
                NumeroConstancia = constancia?.Correlativo,
                FechaConstancia = constancia?.FechaConstancia,
                Lineas = lineas,
            });
        }

        private List<DetalleRetiroItem> Lineas(int idAutorizacionRetiro)
        {
            return _db.DetAutorizacionRetiros
                .Where(x => x.IdAutorizacionRetiro == idAutorizacionRetiro)
                .Select(x => new DetalleRetiroItem
                {
                    CodigoProducto = x.IdDetOrdenIngresoNavigation.IdProductoNavigation.Codigo,
                    Producto = x.IdDetOrdenIngresoNavigation.IdProductoNavigation.Descripcion,
                    Lote = x.IdDetOrdenIngresoNavigation.Lote,
                    IdOrdenIngreso = x.IdDetOrdenIngresoNavigation.IdOrdenIngreso,
                    NumeroOrdenIngreso = x.IdDetOrdenIngresoNavigation.IdOrdenIngresoNavigation.Correlativo,
                    SerieGuia = x.SerieGuia,
                    NumeroGuia = x.NumeroGuia,
                    CantidadBultos = x.CantidadBultos,
                    BultosEntregados = x.DetConstanciaEntregas
                        .Where(dc => dc.IdDetAutorizacionRetiro == x.IdDetAutorizacionRetiro)
                        .Sum(dc => dc.CantidadBultos),
                    UnidadBulto = x.IdDetOrdenIngresoNavigation.IdProductoNavigation.UnidadBulto,
                }).ToList();
        }

        private AutorizacionRetiroItem Cabecera(AutorizacionRetiro a, List<DetalleRetiroItem> lineas) =>
        new()
        {
            IdAutorizacionRetiro = a.IdAutorizacionRetiro,
            Correlativo = a.Correlativo,
            FechaAutorizacion = a.FechaAutorizacion,
            CantidadProductos = lineas.Count,
            TotalBultos = lineas.Sum(l => l.CantidadBultos),
            TotalEntregados = lineas.Sum(l => l.BultosEntregados),
            TieneConstancia = _db.ConstanciaEntregas.Any(c => c.IdAutorizacionRetiro == a.IdAutorizacionRetiro),
            DetalleTexto = string.Join(" ", lineas.Select(l => $"{l.Producto} {l.CodigoProducto} {l.Lote} {l.GuiaRemision}")),
        };*/
    }
}
