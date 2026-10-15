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
    public List<ExistenciaItem> ObtenerExistencias(int idCliente)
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

        return existencias.ToList();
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
}
