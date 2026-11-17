using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models.Despachos;
using System.ComponentModel;


namespace PortalAutoatencion.Web.Services.Sql
{
    public class DespachoServiceSql : IDespachoService
    {
        private readonly PortalDbContext _db;
        private readonly IBitacoraService _bitacoraService;
        public DespachoServiceSql(PortalDbContext db, IBitacoraService bitacoraService)
        {
            _db = db;
            _bitacoraService = bitacoraService;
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
                                d.IdDetOrdenIngresoNavigation.IdProductoNavigation.CodigoProducto.Contains(texto) ||

                                d.IdDetOrdenIngresoNavigation.DescripcionProducto1.Contains(texto) ||

                                (d.IdDetOrdenIngresoNavigation.Lote != null && d.IdDetOrdenIngresoNavigation.Lote.Contains(texto)) ||

                                (d.SerieGuia != null && d.SerieGuia.Contains(texto)) ||

                                (d.NumeroGuia != null && d.NumeroGuia.Contains(texto)) ||

                                (d.SerieGuia != null && d.NumeroGuia != null && (d.SerieGuia + "-" + d.NumeroGuia).Contains(texto))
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
                        CodigoProducto = x.IdDetOrdenIngresoNavigation.IdProductoNavigation.CodigoProducto,
                        Producto = x.IdDetOrdenIngresoNavigation.DescripcionProducto1,
                        Lote = x.IdDetOrdenIngresoNavigation.Lote,
                        IdOrdenIngreso = x.IdDetOrdenIngresoNavigation.IdOrdenIngreso,
                        NumeroOrdenIngreso = x.IdDetOrdenIngresoNavigation.IdOrdenIngresoNavigation.Correlativo,
                        SerieGuia = x.SerieGuia,
                        NumeroGuia = x.NumeroGuia,
                        CantidadBultos = x.CantidadBulto,
                        BultosEntregados = x.DetConstanciaEntregas
                            .Where(dc => dc.IdDetAutorizacionRetiro == x.IdDetAutorizacionRetiro)
                            .Sum(dc => dc.CantidadBulto),
                        UnidadBulto = x.IdDetOrdenIngresoNavigation.IdProductoNavigation.IdUnidadNavigation.SiglaUnidadBulto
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
            //
            //
            await RegistrarBitacora("Exitoso", "Consulta de despachos" + (filtro != null ? $" con filtro" : ""), "", "Consultar Despachos", "AutorizacionRetiros");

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
            {
                await RegistrarBitacora("Fallido", $"Consulta de detalle de despachos de autorización con ID {idAutorizacionRetiro}. No encontrada", idAutorizacionRetiro.ToString(), "Consultar Detalle", "AutorizacionRetiros");
                return null;
            }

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

            //
            //obtención de detalle de despacho exitosa, registro en bitácora
            await RegistrarBitacora("Exitoso", $"Consulta de detalle de despachos de autorización {autorizacion.Correlativo}", autorizacion.IdAutorizacionRetiro.ToString(), "Consultar Detalle", "DetAutorizacionRetiro");

            return new DespachoDetalleViewModel
            {
                Autorizacion = Cabecera(autorizacion, lineas, constancia is not null),
                NumeroConstancia = constancia?.Correlativo,
                FechaConstancia = constancia?.FechaConstancia,
                Lineas = lineas
            };
        }

        private async Task RegistrarBitacora(string resultado, string detalle, string idAfectado, string accion, string entidad)
        {
            //obtención de permanencias exitosa, registro en bitácora
            await _bitacoraService.CrearBitacoraAsync(accion, "Despachos", entidad, idAfectado, resultado, detalle);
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
                    CodigoProducto = x.IdDetOrdenIngresoNavigation.IdProductoNavigation.CodigoProducto,
                    Producto = x.IdDetOrdenIngresoNavigation.DescripcionProducto1,
                    Lote = x.IdDetOrdenIngresoNavigation.Lote,
                    IdOrdenIngreso = x.IdDetOrdenIngresoNavigation.IdOrdenIngreso,
                    NumeroOrdenIngreso = x.IdDetOrdenIngresoNavigation.IdOrdenIngresoNavigation.Correlativo,
                    SerieGuia = x.SerieGuia,
                    NumeroGuia = x.NumeroGuia,
                    CantidadBultos = x.CantidadBulto,
                    BultosEntregados = x.DetConstanciaEntregas
                        .Where(dc =>
                            dc.IdDetAutorizacionRetiro ==
                            x.IdDetAutorizacionRetiro)
                        .Sum(dc => dc.CantidadBulto),
                    UnidadBulto = x.IdDetOrdenIngresoNavigation.IdProductoNavigation.IdUnidadNavigation.SiglaUnidadBulto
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

    }
}