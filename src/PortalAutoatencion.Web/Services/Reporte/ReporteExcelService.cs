using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models;

namespace PortalAutoatencion.Web.Services.Reporte
{
    public class ReporteExcelService : IReporteExcelService
    {
        private readonly PortalDbContext _db;
        public ReporteExcelService(PortalDbContext db) => _db = db;
        private readonly int DIAS_VENCIMIENTO = 30;   // RN03 del CU01: "El sistema debe generar un reporte de los depósitos aduaneros que se encuentren vencidos o por vencer en los próximos 30 días."

        private record LoteSaldo(string Orden, bool IsAduanero, DateTime? VenceRegimen, string Codigo,
                              string Descripcion, string Unidad, string Lote, DateTime? VenceProducto, decimal Saldo, string Dua);

        public async Task<ReporteArchivo> GenerarAsync(ReporteProgramado rep, string nombreCliente, string ruc,
            DateTime fechaProgramada, DateTime fechaGeneracion, CancellationToken ct = default)
        {
            using var wb = new XLWorkbook();

            // Periodo de los movimientos: los días completos anteriores a la fecha programada.
            var hasta = fechaProgramada.Date.AddDays(-1);
            var desde = rep.Frecuencia == "Mensual" ? fechaProgramada.Date.AddMonths(-1) : fechaProgramada.Date.AddDays(-7);

            switch (rep.TipoReporte)
            {
                case "Existencias": await HojaInventarioAsync(wb, rep.IdCliente, nombreCliente, ruc, fechaGeneracion, ct); break;
                case "Movimientos": await HojaMovimientosAsync(wb, rep.IdCliente, nombreCliente, ruc, desde, hasta, ct); break;
                case "Permanencia aduanera": await HojaVencimientosAsync(wb, rep.IdCliente, nombreCliente, ruc, fechaGeneracion, ct); break;
                case "Estado de cuenta": await HojaEstadoDeCuenta(wb, rep.IdCliente, nombreCliente, ruc, desde, fechaGeneracion, ct); break;
                default: throw new NotSupportedException($"Tipo de reporte no soportado: {rep.TipoReporte}");
            }

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            var nombre = $"Reporte_{rep.TipoReporte}_{ruc}_{fechaGeneracion:yyyyMMdd_HHmm}.xlsx";
            return new ReporteArchivo(nombre, ms.ToArray());
        }

        // ---------- Datos ----------

        /// <summary>Saldo por lote = bultos ingresados - bultos entregados (constancias de entrega). Solo saldo > 0.</summary>
        private async Task<List<LoteSaldo>> CalcularSaldosAsync(int idCliente, CancellationToken ct)
        {
            var ingresos = await (from d in _db.DetOrdenIngresos
                                  join o in _db.OrdenIngresos on d.IdOrdenIngreso equals o.IdOrdenIngreso
                                  join p in _db.Productos on d.IdProducto equals p.IdProducto
                                  join u in _db.UnidadBultos on p.IdUnidad equals u.IdUnidadBulto
                                  where o.IdCliente == idCliente
                                  select new
                                  {
                                      d.IdDetOrdenIngreso,
                                      o.Ano,
                                      o.Correlativo,
                                      o.IsAduanero,
                                      o.FechaVencimientoRegimen,
                                      p.CodigoProducto,
                                      p.Descripcion1,
                                      u.SiglaUnidadBulto,
                                      d.Lote,
                                      d.FechaVencimiento,
                                      Ingresado = (decimal)d.CantidadBulto,
                                      o.Dua
                                  }).AsNoTracking().ToListAsync();

            var entregado = await (from dc in _db.DetConstanciaEntregas
                                   join da in _db.DetAutorizacionRetiros on dc.IdDetAutorizacionRetiro equals da.IdDetAutorizacionRetiro
                                   join a in _db.AutorizacionRetiros on da.IdAutorizacionRetiro equals a.IdAutorizacionRetiro
                                   where a.IdCliente == idCliente
                                   group dc by da.IdDetOrdenIngreso into g
                                   select new { Id = g.Key, Total = g.Sum(x => (decimal)x.CantidadBulto) })
                                  .ToDictionaryAsync(x => x.Id, x => x.Total, ct);

            return ingresos
                .Select(i => new LoteSaldo($"{i.Ano}-{i.Correlativo}", i.IsAduanero, i.FechaVencimientoRegimen?.ToDateTime(TimeOnly.MinValue), i.CodigoProducto,
                                           i.Descripcion1, i.SiglaUnidadBulto, i.Lote, i.FechaVencimiento?.ToDateTime(TimeOnly.MinValue),
                                           i.Ingresado - (entregado.TryGetValue(i.IdDetOrdenIngreso, out var e) ? e : 0m), i.Dua))
                .Where(x => x.Saldo > 0)
                .ToList();
        }

        // ---------- Hojas ----------

        private async Task HojaInventarioAsync(XLWorkbook wb, int idCliente, string cliente, string ruc, DateTime fecha, CancellationToken ct)
        {
            var datos = (await CalcularSaldosAsync(idCliente, ct)).OrderBy(x => x.Codigo).ThenBy(x => x.Lote).ToList();
            var ws = wb.AddWorksheet("Inventario");
            var fila = Encabezado(ws, "Reporte de inventario (existencias)", cliente, ruc, $"Saldos al {fecha:dd/MM/yyyy HH:mm}");
            Tabla(ws, fila,
                new[] { "Orden de ingreso", "Tipo", "Código", "Producto", "Unidad", "Lote", "Vence (producto)", "Vence (régimen)", "Saldo (bultos)" },
                datos.Select(x => new object?[] { x.Orden, x.IsAduanero ? "Aduanero" : "Nacionalizado", x.Codigo, x.Descripcion,
                                              x.Unidad, x.Lote, x.VenceProducto, x.IsAduanero ? x.VenceRegimen : null, x.Saldo }));
        }

        private async Task HojaMovimientosAsync(XLWorkbook wb, int idCliente, string cliente, string ruc, DateTime desde, DateTime hasta, CancellationToken ct)
        {
            var limite = hasta.AddDays(1);

            var ingresos = await (from d in _db.DetOrdenIngresos
                                  join o in _db.OrdenIngresos on d.IdOrdenIngreso equals o.IdOrdenIngreso
                                  join p in _db.Productos on d.IdProducto equals p.IdProducto
                                  where o.IdCliente == idCliente && o.FechaIngreso >= desde && o.FechaIngreso < limite
                                  select new { o.FechaIngreso, o.Ano, o.Correlativo, o.NumeroDocumentoRef, p.CodigoProducto, p.Descripcion1, d.Lote, Bultos = d.CantidadBulto })
                                 .AsNoTracking().ToListAsync(ct);

            var despachos = await (from dc in _db.DetConstanciaEntregas
                                   join c in _db.ConstanciaEntregas on dc.IdConstanciaEntrega equals c.IdConstanciaEntrega
                                   join da in _db.DetAutorizacionRetiros on dc.IdDetAutorizacionRetiro equals da.IdDetAutorizacionRetiro
                                   join a in _db.AutorizacionRetiros on da.IdAutorizacionRetiro equals a.IdAutorizacionRetiro
                                   join d in _db.DetOrdenIngresos on da.IdDetOrdenIngreso equals d.IdDetOrdenIngreso
                                   join p in _db.Productos on d.IdProducto equals p.IdProducto
                                   where a.IdCliente == idCliente && c.FechaConstancia >= desde && c.FechaConstancia < limite
                                   select new { c.FechaConstancia, c.Correlativo, da.SerieGuia, da.NumeroGuia, p.CodigoProducto, p.Descripcion1, d.Lote, Bultos = dc.CantidadBulto })
                                  .AsNoTracking().ToListAsync(ct);

            var filas = ingresos.Select(x => new { Fecha = (DateTime)x.FechaIngreso, Fila = new object?[] { x.FechaIngreso, "Ingreso", $"OI {x.Ano}-{x.Correlativo}", x.NumeroDocumentoRef, x.CodigoProducto, x.Descripcion1, x.Lote, x.Bultos } })
                .Concat(despachos.Select(x => new { Fecha = (DateTime)x.FechaConstancia, Fila = new object?[] { x.FechaConstancia, "Despacho", $"CE {x.Correlativo}", $"{x.SerieGuia}-{x.NumeroGuia}", x.CodigoProducto, x.Descripcion1, x.Lote, x.Bultos } }))
                .OrderBy(x => x.Fecha).Select(x => x.Fila).ToList();

            var ws = wb.AddWorksheet("Movimientos");
            var fila = Encabezado(ws, "Reporte de movimientos (ingresos y despachos)", cliente, ruc, $"Periodo: {desde:dd/MM/yyyy} al {hasta:dd/MM/yyyy}");
            Tabla(ws, fila, new[] { "Fecha", "Movimiento", "Documento", "Guía de remisión", "Código", "Producto", "Lote", "Bultos" }, filas);
        }

        private async Task HojaVencimientosAsync(XLWorkbook wb, int idCliente, string cliente, string ruc, DateTime fecha, CancellationToken ct)
        {
            var datos = (await CalcularSaldosAsync(idCliente, ct))
                .Where(x => x.IsAduanero && x.VenceRegimen != null)
                .OrderBy(x => x.VenceRegimen).ThenBy(x => x.Codigo)
                .Select(x =>
                {
                    var dias = (x.VenceRegimen!.Value.Date - fecha.Date).Days;
                    var estado = dias < 0 ? "Vencido" : dias <= DIAS_VENCIMIENTO ? "Por vencer" : "En plazo";   // RN03 del CU01
                    return new object?[] { x.Orden, x.Dua, x.Codigo, x.Descripcion, x.Lote, x.Saldo, x.VenceRegimen, dias, estado };
                }).ToList();

            var ws = wb.AddWorksheet("Venc.Aduanero");
            var fila = Encabezado(ws, "Reporte de vencimientos de depósito aduanero", cliente, ruc, $"Situación al {fecha:dd/MM/yyyy}");
            Tabla(ws, fila, new[] { "Orden de ingreso", "DAM", "Código", "Producto", "Lote", "Saldo (bultos)", "Vence (régimen)", "Días restantes", "Estado" }, datos);
        }
        private async Task HojaEstadoDeCuenta(XLWorkbook wb, int idCliente, string cliente, string ruc, DateTime fechaDesde, DateTime fechaHasta, CancellationToken ct)
        {
            var datos = await (from f in _db.Facturados
                               join c in _db.Clientes on f.IdCliente equals c.IdCliente
                               where f.IdCliente == idCliente && f.FechaEmision >= DateOnly.FromDateTime(fechaDesde) && f.FechaEmision < DateOnly.FromDateTime(fechaHasta.AddDays(1))
                               select new { f.FechaEmision, f.FechaVencimiento, f.Serie, f.Numdoc, f.Total, f.Saldo, f.Cobrado })
                               .OrderByDescending(x => x.FechaEmision)
                               .AsNoTracking().ToListAsync(ct);

            var filas = datos
                .Select(x => new object?[] { x.FechaEmision, x.FechaVencimiento, $"{x.Serie}-{x.Numdoc}", DateOnly.FromDateTime(HoraLocal.Ahora()).DayNumber - x.FechaVencimiento.DayNumber, x.Total, x.Cobrado, x.Saldo })
                .ToList();

            var ws = wb.AddWorksheet("EstadoCuenta");
            var fila = Encabezado(ws, "Estado de cuenta", cliente, ruc, $"Al {fechaHasta:dd/MM/yyyy}");
            Tabla(ws, fila, new[] { "Fecha emisión", "Fecha vencimiento", "Documento", "Días venc.", "Total", "Cobrado", "Saldo" }, filas);
        }

        // ---------- Formato ----------

        private static int Encabezado(IXLWorksheet ws, string titulo, string cliente, string ruc, string subtitulo)
        {
            ws.Cell(1, 1).Value = titulo;
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontSize = 14;
            ws.Cell(2, 1).Value = $"Cliente: {cliente}  |  RUC: {ruc}";
            ws.Cell(3, 1).Value = subtitulo;
            return 5;
        }

        private static void Tabla(IXLWorksheet ws, int filaInicio, string[] cabeceras, IEnumerable<object?[]> filas)
        {
            for (int c = 0; c < cabeceras.Length; c++)
            {
                var h = ws.Cell(filaInicio, c + 1);
                h.Value = cabeceras[c];
                h.Style.Font.Bold = true;
                h.Style.Font.FontColor = XLColor.White;
                h.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
            }

            int r = filaInicio + 1;
            foreach (var f in filas)
            {
                for (int c = 0; c < f.Length; c++)
                {
                    var cell = ws.Cell(r, c + 1);
                    cell.Value = XLCellValue.FromObject(f[c]);
                    if (f[c] is DateTime) cell.Style.DateFormat.Format = "dd/MM/yyyy";
                    else if (f[c] is decimal) cell.Style.NumberFormat.Format = "#,##0.##";
                }
                r++;
            }

            if (r == filaInicio + 1) ws.Cell(r, 1).Value = "Sin registros para el periodo.";
            else ws.Range(filaInicio, 1, r - 1, cabeceras.Length).SetAutoFilter();

            ws.SheetView.FreezeRows(filaInicio);
            ws.Columns().AdjustToContents(filaInicio, filaInicio + 200);
        }
    }
}