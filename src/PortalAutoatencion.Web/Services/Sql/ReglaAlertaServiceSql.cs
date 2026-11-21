// ============================================================
// ReglaAlertaServiceSql.cs
// Implementación real con Entity Framework Core / SQL Server
// para las reglas de alerta de permanencia aduanera (OE3).
// Tabla: ReglaAlertaPermanencia.
// ============================================================

using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Alertas;

namespace PortalAutoatencion.Web.Services.Sql;

public class ReglaAlertaServiceSql : IReglaAlertaService
{
    private readonly PortalDbContext _context;
    private const int DiasMaximos = 365;
    private readonly IBitacoraService _bitacoraService;

    public ReglaAlertaServiceSql(PortalDbContext context, IBitacoraService bitacoraService)
    {
        _context = context;
        _bitacoraService = bitacoraService;
    }

    public async Task<List<ReglaAlertaItem>> ObtenerReglasAsync()
    {
        return await (from r in _context.Set<ReglaAlertaPermanencium>()
                      orderby r.DiasAnticipacion descending
                      select new ReglaAlertaItem
                      {
                          IdRegla = r.IdRegla,
                          DiasAnticipacion = r.DiasAnticipacion,
                          Activo = r.IsActivo,
                          FechaRegistro = r.FechaRegistro,
                          AlertasEnviadas = 0
                      })
                      .AsNoTracking()
                      .ToListAsync();
    }

    public async Task<ResultadoOperacion> CrearReglaAsync(int diasAnticipacion)
    {
        // 1. Rango válido
        if (diasAnticipacion is < 1 or > DiasMaximos)
            return ResultadoOperacion.Error($"Los días deben estar entre 1 y {DiasMaximos}.");

        // 2. Unicidad de días (Restricción UQ_ReglaAlerta_Dias en SQL)
        var existente = await _context.Set<ReglaAlertaPermanencium>()
            .FirstOrDefaultAsync(r => r.DiasAnticipacion == diasAnticipacion);

        if (existente is not null)
        {
            await RegistrarBitacora("Crear Regla", "Regla Permanencia", "Fallido", $"Regla no creada. Existe otra regla con {diasAnticipacion} días", existente.IdRegla.ToString() );
            return ResultadoOperacion.Error(existente.IsActivo
                ? $"Ya existe una regla de {diasAnticipacion} días."
                : $"Ya existe una regla de {diasAnticipacion} días desactivada: actívala.");
        }

        // 3. Guardar nueva regla
        var regla = new ReglaAlertaPermanencium
        {
            DiasAnticipacion = diasAnticipacion,
            IsActivo = true,
            FechaRegistro = HoraLocal.Ahora()
        };

        _context.Set<ReglaAlertaPermanencium>().Add(regla);
        await _context.SaveChangesAsync();

        await RegistrarBitacora("Crear Regla", "Reglas de Alerta", "Exitoso", $"Regla creada correctamente", regla.IdRegla.ToString());

        return ResultadoOperacion.Ok($"Se creó la regla: se avisará {diasAnticipacion} días antes del vencimiento.");
    }

    private async Task RegistrarBitacora(string accion,string modulo, string resultado, string detalle, string idAfectado)
    {
        //obtención de permanencias exitosa, registro en bitácora
        await _bitacoraService.CrearBitacoraAsync(accion, modulo, "ReglaAlertaPermanencia", idAfectado, resultado, detalle);
    }

    public async Task<ResultadoOperacion> CambiarEstadoAsync(int idRegla, bool activo)
    {
        var regla = await _context.Set<ReglaAlertaPermanencium>().FindAsync(idRegla);
        if (regla is null)
        {
            //registrar bitacora
            await RegistrarBitacora("Cambiar Estado Regla", "Reglas de Alerta", "Fallido", $"No se encontró la regla con Id {idRegla}", idRegla.ToString());
            return ResultadoOperacion.Error("La regla ya no existe.");
        }

        regla.IsActivo = activo;
        await _context.SaveChangesAsync();

        //registrar bitacora
        await RegistrarBitacora("Cambiar Estado Regla", "Reglas de Alerta", "Exitoso", $"Se {(activo ? "activó" : "desactivó")} la regla de {regla.DiasAnticipacion} días.", regla.IdRegla.ToString());

        return ResultadoOperacion.Ok(activo
            ? $"Se activó la regla de {regla.DiasAnticipacion} días."
            : $"Se desactivó la regla de {regla.DiasAnticipacion} días. Ya no se enviarán esas alertas.");
    }
}