using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Models.Existencias;

namespace PortalAutoatencion.Web.Services.Sql
{
    public class ExistenciaServiceSql : IExistenciaService
    {
        private readonly PortalDbContext _db;
        private readonly IBitacoraService _bitacoraService;
        public ExistenciaServiceSql(PortalDbContext db, IBitacoraService bitacoraService)
        {
            _db = db;
            _bitacoraService = bitacoraService;
        }

        public async Task<List<ExistenciaItem>> ObtenerExistenciasAsync(int idCliente, ExistenciasFiltro? filtro = null)
        {
            // ------------------------------------------------------------
            // 1. Obtener ingresos del cliente
            // ------------------------------------------------------------
            var ingresosDb = await _db.DetOrdenIngresos
                .Include(x=> x.IdProductoNavigation)
                .Include(x => x.IdOrdenIngresoNavigation)
                .Where(x =>
                    x.IdOrdenIngresoNavigation.IdCliente == idCliente).ToListAsync();
            var ingresos = ingresosDb
                .Select(x => new
                {
                    x.IdDetOrdenIngreso,
                    x.IdOrdenIngreso,
                    x.CantidadBulto,
                    x.Lote,
                    x.FechaVencimiento,
                    CodigoProducto = x.IdProductoNavigation.Codigo,
                    Producto = x.IdProductoNavigation.Descripcion,
                    UnidadBulto = x.IdProductoNavigation.UnidadBulto,
                    EsAduanero = x.IdOrdenIngresoNavigation.IsAduanero,
                    FechaIngreso = x.IdOrdenIngresoNavigation.FechaIngreso,
                    FechaVencimientoRegimen = x.IdOrdenIngresoNavigation.FechaVencimientoRegimen,
                    NumeroOrdenIngreso = x.IdOrdenIngresoNavigation.Correlativo
                }).ToList();

            if (ingresos.Count == 0)
                return new List<ExistenciaItem>();


            // ------------------------------------------------------------
            // 2. Obtener IDs necesarios
            // ------------------------------------------------------------
            var idsDetallesIngreso = ingresos
                .Select(x => x.IdDetOrdenIngreso)
                .ToList();

            var idsOrdenesIngreso = ingresos
                .Select(x => x.IdOrdenIngreso)
                .Distinct()
                .ToList();


            // ------------------------------------------------------------
            // 3. Obtener cantidades despachadas agrupadas por detalle
            // ------------------------------------------------------------
            var despachos = await _db.DetAutorizacionRetiros
                .AsNoTracking()
                .Where(x =>
                    idsDetallesIngreso.Contains(x.IdDetOrdenIngreso))
                .GroupBy(x => x.IdDetOrdenIngreso)
                .Select(g => new
                {
                    IdDetOrdenIngreso = g.Key,
                    CantidadDespachada = g.Sum(x => x.CantidadBultos)
                })
                .ToDictionaryAsync(
                    x => x.IdDetOrdenIngreso,
                    x => x.CantidadDespachada);


            // ------------------------------------------------------------
            // 4. Obtener alertas enviadas
            // ------------------------------------------------------------
            var alertas = await _db.AlertaVencimientoAduaneros
                .AsNoTracking()
                .Where(x =>
                    idsOrdenesIngreso.Contains(x.IdOrdenIngreso) &&
                    x.Estado == "Enviada")
                .Select(x => new
                {
                    x.IdOrdenIngreso,
                    x.FechaAlerta,
                    DiasAnticipacion = x.IdReglaNavigation.DiasAnticipacion
                })
                .ToListAsync();


            // ------------------------------------------------------------
            // 5. Obtener la última alerta de cada orden
            // ------------------------------------------------------------
            var ultimasAlertas = alertas
                .GroupBy(x => x.IdOrdenIngreso)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(x => x.FechaAlerta).First());


            // ------------------------------------------------------------
            // 6. Construir existencias
            // ------------------------------------------------------------
            var listaExistencias = new List<ExistenciaItem>();

            foreach (var item in ingresos)
            {
                // Cantidad total despachada
                despachos.TryGetValue(
                    item.IdDetOrdenIngreso,
                    out var cantidadDespachada);

                // Saldo actual
                var saldo =
                    item.CantidadBulto - cantidadDespachada;

                // Solo mostrar productos con existencia
                if (saldo <= 0)
                    continue;

                // Buscar última alerta de la orden
                ultimasAlertas.TryGetValue(
                    item.IdOrdenIngreso,
                    out var alerta);

                var existencia = new ExistenciaItem
                {
                    IdDetOrdenIngreso = item.IdDetOrdenIngreso,
                    IdOrdenIngreso = item.IdOrdenIngreso,
                    NumeroOrdenIngreso = item.NumeroOrdenIngreso,
                    CodigoProducto = item.CodigoProducto,
                    Producto = item.Producto,
                    Lote = item.Lote ?? "",
                    FechaIngreso = item.FechaIngreso.ToDateTime(TimeOnly.MinValue),
                    EsAduanero = item.EsAduanero,
                    FechaVencimientoProducto = item.FechaVencimiento.HasValue ? item.FechaVencimiento.Value.ToDateTime(TimeOnly.MinValue) : null,
                    FechaVencimientoRegimen = item.FechaVencimientoRegimen.HasValue ? item.FechaVencimientoRegimen.Value.ToDateTime(TimeOnly.MinValue) : null,
                    SaldoBultos = saldo,
                    UnidadBulto = item.UnidadBulto,
                    FechaUltimaAlerta = alerta?.FechaAlerta,
                    DiasUltimaAlerta = alerta?.DiasAnticipacion
                };

                listaExistencias.Add(existencia);
            }


            // ------------------------------------------------------------
            // 7. Aplicar filtros calculados
            // ------------------------------------------------------------
            if (filtro is not null)
            {
                // Búsqueda por producto, código o lote
                if (!string.IsNullOrWhiteSpace(filtro.Buscar))
                {
                    var texto = filtro.Buscar.Trim();
                    listaExistencias = listaExistencias.Where(e =>
                        e.Producto.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                        e.CodigoProducto.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                        (e.Lote ?? "").Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                        e.NumeroOrdenIngreso.Contains(texto,StringComparison.OrdinalIgnoreCase)
                        ).ToList();
                }

                // Estado del plazo y tipo
                if (!string.IsNullOrEmpty(filtro.Estado)) listaExistencias = listaExistencias.Where(e => e.Estado == filtro.Estado).ToList();
                if (filtro.Tipo == "Aduanero") listaExistencias = listaExistencias.Where(e => e.EsAduanero).ToList();
                else if (filtro.Tipo == "Nacionalizado") listaExistencias = listaExistencias.Where(e => !e.EsAduanero).ToList();
            }


            //
            //registro en bitácora de la consulta de existencias
            await _bitacoraService.CrearBitacoraAsync("Consultar Existencias", "Existencias", "Existencias", "", "Exitoso", "Consulta de existencias"+ (filtro != null ? $" con filtro" : ""));
            //
            //
            // ------------------------------------------------------------
            // 8. Ordenar resultado
            // ------------------------------------------------------------
            return listaExistencias
                .OrderBy(e => e.DiasRestantes ?? int.MaxValue)
                .ToList();
        }
        private async Task RegistrarBitacora(string resultado, string detalle)
        {
            //obtención de permanencias exitosa, registro en bitácora
            await _bitacoraService.CrearBitacoraAsync("Consultar permanencias", "Permanencia", "OrdenIngreso", "", resultado, detalle);
        }
    }
}
