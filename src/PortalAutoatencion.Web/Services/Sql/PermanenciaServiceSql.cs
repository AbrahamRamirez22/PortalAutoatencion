using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Models.Permanencia;

namespace PortalAutoatencion.Web.Services.Sql
{
    public class PermanenciaServiceSql : IPermanenciaService
    {
        private readonly PortalDbContext _db;
        private readonly IBitacoraService _bitacoraService;
        private List<PermanenciaItem> ListaClientesEnPermanencia= new();
        public PermanenciaServiceSql(PortalDbContext db, IBitacoraService bitacoraService)
        {
            _db = db;
            _bitacoraService = bitacoraService;
        }

        public async Task<List<PermanenciaItem>> ObtenerAsync(FiltroPermanencia? filtro = null)
        {
            var reglasActivas = await _db.ReglaAlertaPermanencia
                .Where(r => r.IsActivo).Select(r => r.DiasAnticipacion).ToListAsync();

            var items = await _db.OrdenIngresos
                .Where(o =>
                    (o.IsAduanero && o.FechaVencimientoRegimen != null) &&
                    (o.IdClienteNavigation.IsPortalActivo) &&
                    (filtro == null ||
                    (filtro.IdCliente == null || o.IdCliente == filtro.IdCliente)
                    ))
                .Select(o => new PermanenciaItem
                {
                    IdOrdenIngreso = o.IdOrdenIngreso,
                    NumeroOrdenIngreso = o.Correlativo,
                    IdCliente = o.IdCliente,
                    Cliente = o.IdClienteNavigation.NombreCliente,
                    Descripcion = o.DescripcionMercaderia,
                    FechaIngreso = o.FechaIngreso,
                    SaldoBultos = o.DetOrdenIngresos.Sum(d => d.CantidadBulto -
                        d.DetAutorizacionRetiros.Sum(a => a.CantidadBulto)),
                    FechaVencimientoRegimen = o.FechaVencimientoRegimen!.Value.ToDateTime(TimeOnly.MinValue),
                    Alertas = _db.AlertaVencimientoAduaneros
                        .Where(a => a.IdOrdenIngreso == o.IdOrdenIngreso)
                        .OrderByDescending(a => a.FechaAlerta)
                        .Select(a => new AlertaEnviada
                        {
                            FechaAlerta = a.FechaAlerta,
                            DiasRegla = a.IdReglaNavigation.DiasAnticipacion,
                            Estado = a.Estado,
                            Correos = a.CorreosNotificados
                        }).ToList()
                })
                .Where(i => i.SaldoBultos > 0)
                .OrderByDescending(x => x.FechaVencimientoRegimen)
                .ToListAsync();

            foreach (var item in items)
            {
                var proxima = reglasActivas.Where(d => d < item.DiasRestantes)
                    .OrderByDescending(d => d).Cast<int?>().FirstOrDefault();

                item.DiasProximoAviso = proxima;
                item.FechaProximoAviso = proxima.HasValue
                    ? item.FechaVencimientoRegimen.Date.AddDays(-proxima.Value)
                    : null;
            }

            //colocar el filtro por cliente en bnuscar
            //verificar si el combo cliente es filtrado
            if (filtro is not null)
            {
                if (filtro.IdCliente is not null)
                    items = items.Where(i => i.IdCliente == filtro.IdCliente).ToList();

                if (!string.IsNullOrEmpty(filtro.Estado))
                    items = items.Where(i => i.Estado == filtro.Estado).ToList();

                if (!string.IsNullOrWhiteSpace(filtro.Buscar))
                {
                    var texto = filtro.Buscar.Trim();
                    items = items.Where(i =>
                        i.NumeroOrdenIngreso.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                        (i.Descripcion != null && i.Descripcion.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                        i.Cliente.Contains(texto, StringComparison.OrdinalIgnoreCase)
                        )
                    ).ToList();
                }
            }
            //obtención de permanencias exitosa, registro en bitácora
            await RegistrarBitacora("Exitoso", "Consulta de permanencias" + (filtro != null ? $" con filtro" : ""), filtro);
            //
            //
            ListaClientesEnPermanencia = items.GroupBy(i => i.IdCliente)
                .Select(g => new PermanenciaItem
                {
                    IdCliente = g.Key,
                    Cliente = g.First().Cliente
                }).ToList();
            return items.OrderBy(i => i.DiasRestantes).ToList();
        }

        public async Task<List<ClienteOpcion>> ObtenerClientesAsync()
        {
            /*var ordenes = await ObtenerAsync();
            return await _db.Clientes
                .Where(x => ordenes.Select(o => o.IdCliente).Contains(x.IdCliente))
                .Select(x => new ClienteOpcion(IdCliente: x.IdCliente, Nombre: x.NombreCliente) { }).ToListAsync();*/
            return await Task.FromResult(ListaClientesEnPermanencia
                .Select(c => new ClienteOpcion(IdCliente: c.IdCliente, Nombre: c.Cliente))
                .OrderBy(c=> c.Nombre)
                .ToList());
        }
        private async Task RegistrarBitacora(string resultado, string detalle, FiltroPermanencia? filtro)
        {
            //obtención de permanencias exitosa, registro en bitácora
            await _bitacoraService.CrearBitacoraAsync("Consultar permanencias", "Permanencia", "OrdenIngreso", "", resultado, detalle);
            //
            //
        }
    }
}
