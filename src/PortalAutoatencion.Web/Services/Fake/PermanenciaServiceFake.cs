// ============================================================
// PermanenciaServiceFake
// Implementación de prueba de IPermanenciaService con DatosPrueba.
// Saldo de la orden = bultos ingresados − bultos entregados
// (igual que Existencias, para que los números cuadren).
// Próximo aviso = la regla activa más cercana que aún no se cumplió.
// ============================================================

using PortalAutoatencion.Web.Models.Permanencia;
using static PortalAutoatencion.Web.Services.Fake.DatosPrueba;

namespace PortalAutoatencion.Web.Services.Fake;

public class PermanenciaServiceFake : IPermanenciaService
{
    public Task<List<PermanenciaItem>> ObtenerAsync(FiltroPermanencia? filtro = null)
    {
        var alertas = Alertas;
        var reglasActivas = Reglas.Where(r => r.IsActivo).Select(r => r.DiasAnticipacion).ToList();

        var ordenes =
            from o in OrdenesIngreso
            where o.IsAduanero && o.FechaVencimientoRegimen != null      // solo depósito aduanero
            join c in Clientes on o.IdCliente equals c.IdCliente
            let saldo = DetOrdenesIngreso
                .Where(d => d.IdOrdenIngreso == o.IdOrdenIngreso)
                .Sum(d => d.CantidadBulto - Entregado(d.IdDetOrdenIngreso))
            where saldo > 0                                              // ya salió todo → no aplica
            select new PermanenciaItem
            {
                IdOrdenIngreso = o.IdOrdenIngreso,
                NumeroOrdenIngreso = o.Correlativo,
                IdCliente = c.IdCliente,
                Cliente = c.NombreCliente,
                Descripcion = o.DescripcionMercaderia,
                FechaIngreso = o.FechaIngreso,
                SaldoBultos = saldo,
                FechaVencimientoRegimen = o.FechaVencimientoRegimen!.Value,
                Alertas = (from a in alertas
                           join r in Reglas on a.IdRegla equals r.IdRegla
                           where a.IdOrdenIngreso == o.IdOrdenIngreso
                           orderby a.FechaAlerta descending
                           select new AlertaEnviada
                           {
                               FechaAlerta = a.FechaAlerta,
                               DiasRegla = r.DiasAnticipacion,
                               Estado = a.Estado,
                               Correos = a.CorreosNotificados
                           }).ToList()
            };

        IEnumerable<PermanenciaItem> resultado = ordenes.ToList();

        // Próximo aviso: la regla activa con más días que todavía no se alcanzó
        foreach (var item in resultado)
        {
            var proxima = reglasActivas
                .Where(dias => dias < item.DiasRestantes)
                .OrderByDescending(dias => dias)
                .Cast<int?>()
                .FirstOrDefault();

            item.DiasProximoAviso = proxima;
            item.FechaProximoAviso = proxima is null ? null : item.FechaVencimientoRegimen.Date.AddDays(-proxima.Value);
        }

        if (filtro is not null)
        {
            if (filtro.IdCliente is not null)
                resultado = resultado.Where(i => i.IdCliente == filtro.IdCliente);
            if (!string.IsNullOrEmpty(filtro.Estado))
                resultado = resultado.Where(i => i.Estado == filtro.Estado);
            if (!string.IsNullOrWhiteSpace(filtro.Buscar))
            {
                var texto = filtro.Buscar.Trim();
                resultado = resultado.Where(i =>
                    i.NumeroOrdenIngreso.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                    (i.Descripcion?.Contains(texto, StringComparison.OrdinalIgnoreCase) ?? false));
            }
        }

        // Lo más urgente primero (vencidas arriba)
        return Task.FromResult(resultado.OrderBy(i => i.DiasRestantes).ToList());
    }

    public Task<List<ClienteOpcion>> ObtenerClientesAsync() =>
        Task.FromResult(Clientes
            .OrderBy(c => c.NombreCliente)
            .Select(c => new ClienteOpcion(c.IdCliente, c.NombreCliente))
            .ToList());

    // Bultos ya entregados de un lote: DetAutorizacionRetiros → DetConstanciaEntregas
    private static int Entregado(int idDetOrdenIngreso) =>
        (from da in DetAutorizaciones
         join dc in DetConstancias on da.IdDetAutorizacionRetiro equals dc.IdDetAutorizacionRetiro
         where da.IdDetOrdenIngreso == idDetOrdenIngreso
         select dc.CantidadBultos).Sum();
}
