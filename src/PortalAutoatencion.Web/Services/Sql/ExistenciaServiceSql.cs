using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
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

        public async Task<int> CantidadLotesPorvencerAsync(int diasUmbral = 30)
        {
            /*return await _db.DetOrdenIngresos
                .Where(x=> 
                    x.CantidadDispBultoAutRet> 0 && 
                    x.IdOrdenIngresoNavigation.IsAduanero && 
                    (x.IdOrdenIngresoNavigation.FechaVencimientoRegimen <= DateOnly.FromDateTime(DateTime.Now.AddDays(30)) &&
                       x.IdOrdenIngresoNavigation.FechaVencimientoRegimen >= DateOnly.FromDateTime(DateTime.Now))
                    )
                .GroupBy(x=> x.IdOrdenIngreso)
                .CountAsync();*/
            var hoy = DateOnly.FromDateTime(DateTime.Today);
            var limite = hoy.AddDays(diasUmbral);

            // Saldo por detalle de ingreso, calculado en la BD (excluyendo autorizaciones anuladas)
            var despachado = _db.DetAutorizacionRetiros
                .Where(r => !r.IdAutorizacionRetiroNavigation.IsAnulada)
                .GroupBy(r => r.IdDetOrdenIngreso)
                .Select(g => new { Id = g.Key, Total = g.Sum(r => r.CantidadBulto) });

            return await _db.OrdenIngresos
                .AsNoTracking()
                .Where(o => o.IsAduanero
                         && o.FechaVencimientoRegimen >= hoy
                         && o.FechaVencimientoRegimen <= limite)
                .Where(o => o.DetOrdenIngresos.Any(d =>
                    d.CantidadBulto > (despachado
                        .Where(x => x.Id == d.IdDetOrdenIngreso)
                        .Select(x => x.Total)
                        .FirstOrDefault())))
                .CountAsync();
        }

        public async Task<List<ExistenciaItem>> ObtenerExistenciasAsync(int idCliente, ExistenciasFiltro? filtro = null)
        {
            // 1. Ingresos con saldo > 0, calculado en SQL, solo columnas necesarias
            var query = _db.DetOrdenIngresos
                .AsNoTracking()
                .Where(d => d.IdOrdenIngresoNavigation.IdCliente == idCliente)
                .Select(d => new
                {
                    d.IdDetOrdenIngreso,
                    d.IdOrdenIngreso,
                    d.Lote,
                    d.FechaVencimiento,
                    Cantidad = d.CantidadBulto,
                    Despachado = _db.DetAutorizacionRetiros
                        .Where(r => r.IdDetOrdenIngreso == d.IdDetOrdenIngreso
                                 && !r.IdAutorizacionRetiroNavigation.IsAnulada)
                        .Sum(r => (decimal?)r.CantidadBulto) ?? 0,
                    CodigoProducto = d.IdProductoNavigation.CodigoProducto,
                    Producto = d.IdProductoNavigation.Descripcion1,
                    UnidadBulto = d.IdProductoNavigation.IdUnidadNavigation.SiglaUnidadBulto,
                    EsAduanero = d.IdOrdenIngresoNavigation.IsAduanero,
                    FechaIngreso = d.IdOrdenIngresoNavigation.FechaIngreso,
                    FechaVencimientoRegimen = d.IdOrdenIngresoNavigation.FechaVencimientoRegimen,
                    NumeroOrdenIngreso = d.IdOrdenIngresoNavigation.Correlativo
                })
                .Where(x => x.Cantidad - x.Despachado > 0);   // saldo > 0 en la BD

            // 2. Filtros
            if (filtro is not null)
            {
                if (!string.IsNullOrWhiteSpace(filtro.Buscar))
                {
                    var texto = filtro.Buscar.Trim();
                    query = query.Where(x =>
                        x.Producto.Contains(texto) ||
                        x.CodigoProducto.Contains(texto) ||
                        (x.Lote != null && x.Lote.Contains(texto)) ||
                        x.NumeroOrdenIngreso.Contains(texto));
                }

                if (filtro.Tipo == "Aduanero") query = query.Where(x => x.EsAduanero);
                else if (filtro.Tipo == "Nacionalizado") query = query.Where(x => !x.EsAduanero);
            }

            var ingresos = await query.ToListAsync();

            // Registrar consulta en bitácora (incluye búsquedas sin resultados para el indicador PA)
            await _bitacoraService.CrearBitacoraAsync("Consultar Existencias", "Existencias",
                "Existencias", "", "Exitoso",
                "Consulta de existencias" + (filtro != null ? " con filtro" : ""));

            if (ingresos.Count == 0)
                return new List<ExistenciaItem>();

            // 3. Última alerta enviada por orden
            var ultimasAlertas = (await _db.AlertaVencimientoAduaneros
                    .AsNoTracking()
                    .Where(a => a.Estado == "Enviada"
                             && a.IdOrdenIngresoNavigation.IdCliente == idCliente)
                    .Select(a => new
                    {
                        a.IdOrdenIngreso,
                        a.FechaAlerta,
                        a.IdReglaNavigation.DiasAnticipacion
                    })
                    .ToListAsync())
                .GroupBy(a => a.IdOrdenIngreso)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.FechaAlerta).First());

            // 4. Construir existencias
            var lista = ingresos.Select(item =>
            {
                ultimasAlertas.TryGetValue(item.IdOrdenIngreso, out var alerta);
                return new ExistenciaItem
                {
                    IdDetOrdenIngreso = item.IdDetOrdenIngreso,
                    IdOrdenIngreso = item.IdOrdenIngreso,
                    NumeroOrdenIngreso = item.NumeroOrdenIngreso,
                    CodigoProducto = item.CodigoProducto,
                    Producto = item.Producto,
                    Lote = item.Lote ?? "",
                    FechaIngreso = item.FechaIngreso,
                    EsAduanero = item.EsAduanero,
                    FechaVencimientoProducto = item.FechaVencimiento?.ToDateTime(TimeOnly.MinValue),
                    FechaVencimientoRegimen = item.FechaVencimientoRegimen?.ToDateTime(TimeOnly.MinValue),
                    SaldoBultos = item.Cantidad - item.Despachado,
                    UnidadBulto = item.UnidadBulto,
                    FechaUltimaAlerta = alerta?.FechaAlerta,
                    DiasUltimaAlerta = alerta?.DiasAnticipacion
                };
            }).ToList();

            // 5. Estado:
            if (!string.IsNullOrEmpty(filtro?.Estado))
                lista = lista.Where(e => e.Estado == filtro.Estado).ToList();

            //insertar bitácora
            //if (!Istablero)
            //await _bitacoraService.CrearBitacoraAsync("Consultar Existencias", "Existencias",
            //    "Existencias", "", "Exitoso",
            //    "Consulta de existencias" + (filtro != null ? " con filtro" : ""));
            //
            return lista.OrderBy(e => e.DiasRestantes ?? int.MaxValue).ToList();
        }
    }
}
