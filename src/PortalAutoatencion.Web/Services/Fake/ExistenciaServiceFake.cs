// ============================================================
// ExistenciaServiceFake
// Existencias por lote desde DatosPrueba, igual que la vista
// vw_ExistenciasPorLote de la BD:
//   saldo = bultos ingresados − bultos entregados (constancias)
// Así los números cuadran en todas las pantallas.
// ============================================================

using PortalAutoatencion.Web.Models.Existencias;
using static PortalAutoatencion.Web.Services.Fake.DatosPrueba;

namespace PortalAutoatencion.Web.Services.Fake;

public class ExistenciaServiceFake : IExistenciaService
{
    public Task<List<ExistenciaItem>> ObtenerExistenciasAsync(int idCliente, ExistenciasFiltro? filtro = null)
    {
        var existencias =
            from d in DetOrdenesIngreso
            join o in OrdenesIngreso on d.IdOrdenIngreso equals o.IdOrdenIngreso
            join p in Productos on d.IdProducto equals p.IdProducto
            where o.IdCliente == idCliente                       // segregación por depositante
            let entregado = Entregado(d.IdDetOrdenIngreso)
            let saldo = d.CantidadBulto - entregado
            where saldo > 0                                       // ya salió todo → no se muestra
            let alerta = UltimaAlerta(o.IdOrdenIngreso)
            select new ExistenciaItem
            {
                IdDetOrdenIngreso = d.IdDetOrdenIngreso,
                IdOrdenIngreso = o.IdOrdenIngreso,
                CodigoProducto = p.Codigo,
                Producto = p.Descripcion,
                Lote = d.Lote,
                FechaVencimientoProducto = d.FechaVencimiento,
                NumeroOrdenIngreso = o.Correlativo,
                FechaIngreso = o.FechaIngreso,
                SaldoBultos = saldo,
                UnidadBulto = p.UnidadBulto,
                EsAduanero = o.IsAduanero,
                FechaVencimientoRegimen = o.FechaVencimientoRegimen,
                FechaUltimaAlerta = alerta?.Fecha,
                DiasUltimaAlerta = alerta?.Dias,
            };

        IEnumerable<ExistenciaItem> resultado = existencias.ToList();

        if (filtro is not null)
        {
            // Búsqueda por producto, código o lote
            if (!string.IsNullOrWhiteSpace(filtro.Buscar))
            {
                var texto = filtro.Buscar.Trim();
                resultado = resultado.Where(e =>
                    e.Producto.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                    e.CodigoProducto.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                    (e.Lote ?? "").Contains(texto, StringComparison.OrdinalIgnoreCase));
            }

            // Estado del plazo y tipo
            if (!string.IsNullOrEmpty(filtro.Estado)) resultado = resultado.Where(e => e.Estado == filtro.Estado);
            if (filtro.Tipo == "Aduanero") resultado = resultado.Where(e => e.EsAduanero);
            else if (filtro.Tipo == "Nacionalizado") resultado = resultado.Where(e => !e.EsAduanero);
        }

        // Los más urgentes primero; los nacionalizados al final
        return Task.FromResult(resultado.OrderBy(e => e.DiasRestantes ?? int.MaxValue).ToList());
    }

    // Bultos ya entregados de un lote: DetAutorizacionRetiros → DetConstanciaEntregas
    private static int Entregado(int idDetOrdenIngreso) =>
        (from da in DetAutorizaciones
         join dc in DetConstancias on da.IdDetAutorizacionRetiro equals dc.IdDetAutorizacionRetiro
         where da.IdDetOrdenIngreso == idDetOrdenIngreso
         select dc.CantidadBultos).Sum();

    // Última alerta enviada de la orden y su umbral (AlertaVencimientoAduanero + regla)
    private static (DateTime Fecha, int Dias)? UltimaAlerta(int idOrdenIngreso) =>
        (from a in Alertas
         join r in Reglas on a.IdRegla equals r.IdRegla
         where a.IdOrdenIngreso == idOrdenIngreso && a.Estado == "Enviada"
         orderby a.FechaAlerta descending
         select ((DateTime Fecha, int Dias)?)(a.FechaAlerta, r.DiasAnticipacion))
        .FirstOrDefault();

    // Órdenes por vencer de todos los clientes (para el tablero del administrador)
    public async Task<int> CantidadLotesPorvencerAsync(int diasUmbral = 30)
    {
        var total = 0;
        foreach (var cliente in Clientes)
        {
            total += OrdenExistencia.Agrupar(await ObtenerExistenciasAsync(cliente.IdCliente))
                .Count(o => o.Estado == PortalAutoatencion.Web.Models.EstadoAduanero.PorVencer);
        }
        return total;
    }
}
