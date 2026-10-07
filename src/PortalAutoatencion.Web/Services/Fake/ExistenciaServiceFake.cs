// ============================================================
// ExistenciaServiceFake
// Calcula las existencias a partir de los ingresos y despachos
// de prueba, igual que lo hará la versión real:
//   saldo = bultos ingresados − bultos ya entregados
// Así los números cuadran en todas las pantallas.
// ============================================================

using PortalAutoatencion.Web.Models.Existencias;

namespace PortalAutoatencion.Web.Services.Fake;

public class ExistenciaServiceFake : IExistenciaService
{
    private readonly IIngresoService _ingresos;
    private readonly IDespachoService _despachos;

    public ExistenciaServiceFake(IIngresoService ingresos, IDespachoService despachos)
    {
        _ingresos = ingresos;
        _despachos = despachos;
    }

    public List<ExistenciaItem> ObtenerExistencias(int idCliente)
    {
        // 1. Líneas ya entregadas (solo despachos con constancia de entrega)
        var entregadas = _despachos.ObtenerDespachos(idCliente)
            .Where(d => d.TieneConstancia)
            .Select(d => _despachos.ObtenerDetalle(idCliente, d.IdAutorizacionRetiro)!)
            .SelectMany(d => d.Lineas)
            .ToList();

        // 2. Por cada producto ingresado: saldo = ingresado − entregado
        var existencias = new List<ExistenciaItem>();

        foreach (var orden in _ingresos.ObtenerOrdenes(idCliente))
        {
            var detalle = _ingresos.ObtenerDetalle(idCliente, orden.IdOrdenIngreso)!;

            foreach (var linea in detalle.Lineas)
            {
                var entregado = entregadas
                    .Where(e => e.IdOrdenIngreso == orden.IdOrdenIngreso && e.CodigoProducto == linea.CodigoProducto)
                    .Sum(e => e.BultosEntregados);

                var saldo = linea.CantidadBultos - entregado;
                if (saldo <= 0) continue; // ya salió todo

                existencias.Add(new ExistenciaItem
                {
                    CodigoProducto = linea.CodigoProducto,
                    Producto = linea.Producto,
                    Lote = linea.Lote,
                    NumeroOrdenIngreso = orden.NumeroOrden,
                    FechaIngreso = orden.FechaIngreso,
                    SaldoBultos = saldo,
                    UnidadBulto = linea.UnidadBulto,
                    EsAduanero = orden.EsAduanero,
                    FechaVencimientoRegimen = orden.FechaVencimientoRegimen,
                });
            }
        }

        return existencias;
    }
}
