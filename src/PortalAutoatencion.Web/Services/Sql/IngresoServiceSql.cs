using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models.Ingresos;
using PortalAutoatencion.Web.Models.Permanencia;
using System.Net;

namespace PortalAutoatencion.Web.Services.Sql
{
    public class IngresoServiceSql : IIngresoService
    {
        private readonly PortalDbContext _db;
        private readonly IBitacoraService _bitacoraService;
        public IngresoServiceSql(PortalDbContext db, IBitacoraService bitacoraService)
        {
            _db = db;
            _bitacoraService = bitacoraService;
        }

        // ------------------------------------------------------------
        // Obtener listado de órdenes de ingreso
        // ------------------------------------------------------------
        public async Task<List<OrdenIngresoItem>> ObtenerOrdenesAsync(
            int idCliente,
            IngresosFiltro? filtro = null)
        {
            var query = _db.OrdenIngresos
                .AsNoTracking()
                .Where(o => o.IdCliente == idCliente);

            // --------------------------------------------------------
            // Filtros que pueden ejecutarse directamente en SQL
            // --------------------------------------------------------
            if (filtro is not null)
            {
                // Rango de fechas
                if (filtro.Desde.HasValue)
                {
                    var desde = DateOnly.FromDateTime(filtro.Desde.Value.Date);

                    query = query.Where(o => o.FechaIngreso >= desde);
                }

                if (filtro.Hasta.HasValue)
                {
                    var hasta = DateOnly.FromDateTime(filtro.Hasta.Value.Date);

                    query = query.Where(o => o.FechaIngreso <= hasta);
                }

                // Tipo de ingreso
                if (filtro.Tipo == "Aduanero")
                {
                    query = query.Where(o => o.IsAduanero);
                } else if (filtro.Tipo == "Nacionalizado")
                {
                    query = query.Where(o => !o.IsAduanero);
                }

                // Búsqueda por número de orden,
                // descripción, producto, código o lote
                if (!string.IsNullOrWhiteSpace(filtro.Buscar))
                {
                    var texto = filtro.Buscar.Trim();

                    query = query.Where(o =>
                        o.Correlativo.Contains(texto) ||
                        (o.DescripcionMercaderia != null && o.DescripcionMercaderia.Contains(texto)) ||
                        _db.DetOrdenIngresos.Any(d => d.IdOrdenIngreso == o.IdOrdenIngreso &&
                            (
                                d.IdProductoNavigation.Codigo.Contains(texto) ||
                                d.IdProductoNavigation.Descripcion.Contains(texto) ||
                                (d.Lote != null && d.Lote.Contains(texto))
                            )
                        )
                    );
                }
            }

            // --------------------------------------------------------
            // Ejecutar consulta de órdenes
            // --------------------------------------------------------
            var ordenes = await query
                .OrderByDescending(o => o.FechaIngreso)
                .ToListAsync();

            if (ordenes.Count == 0)
                return new List<OrdenIngresoItem>();

            var idsOrdenes = ordenes
                .Select(o => o.IdOrdenIngreso)
                .ToList();

            // --------------------------------------------------------
            // Obtener todos los detalles en una sola consulta
            // --------------------------------------------------------
            var detalles = await _db.DetOrdenIngresos
                .AsNoTracking()
                .Where(d => idsOrdenes.Contains(d.IdOrdenIngreso))
                .Select(d => new
                {
                    d.IdOrdenIngreso,
                    Detalle = new DetalleIngresoItem
                    {
                        CodigoProducto = d.IdProductoNavigation.Codigo,
                        Producto = d.IdProductoNavigation.Descripcion,
                        Lote = d.Lote,
                        FechaVencimiento = d.FechaVencimiento.HasValue
                                ? d.FechaVencimiento.Value.ToDateTime(TimeOnly.MinValue) : null,
                        CantidadBultos = d.CantidadBulto,
                        UnidadBulto = d.IdProductoNavigation.UnidadBulto
                    }
                })
                .ToListAsync();

            // --------------------------------------------------------
            // Agrupar detalles por orden
            // --------------------------------------------------------
            var detallesPorOrden = detalles
                .GroupBy(d => d.IdOrdenIngreso)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(d => d.Detalle).ToList()
                );

            // --------------------------------------------------------
            // Construir resultado
            // --------------------------------------------------------
            var resultado = ordenes
                .Select(o =>
                {
                    var lineas = detallesPorOrden.TryGetValue(o.IdOrdenIngreso, out var lista) ? lista : new List<DetalleIngresoItem>();
                    return Cabecera(o, lineas);
                })
                .ToList();
            //obtención de órdenes exitosa, registro en bitácora
            await RegistrarBitacora("Exitoso", "OrdenIngreso", "","Consulta de ingresos y permanencias aduaneras" + (filtro != null ? $" con filtro" : ""), "Consultar Ingreso");
            //
            return resultado;
        }


        // ------------------------------------------------------------
        // Obtener detalle de una orden
        // El IdCliente evita consultar órdenes de otros clientes
        // ------------------------------------------------------------
        public async Task<OrdenIngresoDetalleViewModel?> ObtenerDetalleAsync(
            int idCliente,
            int idOrdenIngreso)
        {
            var orden = await _db.OrdenIngresos
                .AsNoTracking()
                .FirstOrDefaultAsync(o =>
                    o.IdCliente == idCliente &&
                    o.IdOrdenIngreso == idOrdenIngreso);

            if (orden is null)
            {
                //obtención de detalle de orden fallida, registro en bitácora
                await RegistrarBitacora("Fallido", "DetOrdenIngreso", idOrdenIngreso.ToString(), $"Consulta de detalle de ingresos de orden {idOrdenIngreso}. No encontrada", "Consultar Detalle de Ingreso");
                return null;
            }

            var lineas = await ObtenerLineasAsync(idOrdenIngreso);
            //obtención de detalle de orden exitosa, registro en bitácora
            await RegistrarBitacora("Exitoso", "DetOrdenIngreso", idOrdenIngreso.ToString(), $"Consulta de detalle de ingresos de orden {orden.Correlativo}", "Consultar Detalle de Ingreso");
            //
            //
            return new OrdenIngresoDetalleViewModel
            {
                Orden = Cabecera(orden, lineas),
                Lineas = lineas
            };
        }
        private async Task RegistrarBitacora(string resultado, string entidad, string idAfectado, string detalle, string accion)
        {
            //obtención de permanencias exitosa, registro en bitácora
            await _bitacoraService.CrearBitacoraAsync(accion, "Ingresos", entidad, idAfectado, resultado, detalle);
        }

        // ------------------------------------------------------------
        // Obtener líneas de una orden específica
        // ------------------------------------------------------------
        private async Task<List<DetalleIngresoItem>> ObtenerLineasAsync(
            int idOrdenIngreso)
        {
            return await _db.DetOrdenIngresos
                .AsNoTracking()
                .Where(x => x.IdOrdenIngreso == idOrdenIngreso)
                .Select(x => new DetalleIngresoItem
                {
                    CodigoProducto = x.IdProductoNavigation.Codigo,
                    Producto = x.IdProductoNavigation.Descripcion,
                    Lote = x.Lote,
                    FechaVencimiento = x.FechaVencimiento.HasValue ? x.FechaVencimiento.Value.ToDateTime(TimeOnly.MinValue) : null,
                    CantidadBultos = x.CantidadBulto,
                    UnidadBulto = x.IdProductoNavigation.UnidadBulto
                })
                .ToListAsync();
        }


        // ------------------------------------------------------------
        // Construir cabecera
        // No realiza consultas a la base de datos
        // ------------------------------------------------------------
        private static OrdenIngresoItem Cabecera(
            OrdenIngreso orden,
            List<DetalleIngresoItem> lineas)
        {
            return new OrdenIngresoItem
            {
                IdOrdenIngreso = orden.IdOrdenIngreso,
                Correlativo = orden.Correlativo,
                FechaIngreso = orden.FechaIngreso.ToDateTime(TimeOnly.MinValue),
                EsAduanero = orden.IsAduanero,
                FechaVencimientoRegimen = orden.FechaVencimientoRegimen.HasValue ? orden.FechaVencimientoRegimen.Value.ToDateTime(TimeOnly.MinValue) : null,
                DescripcionMercaderia = orden.DescripcionMercaderia ?? "",
                CantidadProductos = lineas.Count,
                TotalBultos = lineas.Sum(l => l.CantidadBultos),
                ProductosTexto = string.Join(
                    " ",
                    lineas.Select(l =>
                        $"{l.Producto} " +
                        $"{l.CodigoProducto} " +
                        $"{l.Lote}"
                    )
                )
            };
        }
    }
}