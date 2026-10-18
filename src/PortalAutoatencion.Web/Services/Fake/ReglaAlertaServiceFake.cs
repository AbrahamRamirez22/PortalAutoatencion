// ============================================================
// ReglaAlertaServiceFake
// Implementación de prueba de IReglaAlertaService.
// Trabaja sobre DatosPrueba.Reglas; las alertas enviadas salen
// de DatosPrueba.Alertas. Los cambios se pierden al reiniciar.
// ============================================================

using PortalAutoatencion.Web.Models.Alertas;

namespace PortalAutoatencion.Web.Services.Fake;

public class ReglaAlertaServiceFake : IReglaAlertaService
{
    private const int DiasMaximos = 365;

    // La lista de prueba no guarda la fecha de registro: las del script figuran desde hace 6 meses
    private static readonly Dictionary<int, DateTime> FechasRegistro = [];

    public Task<List<ReglaAlertaItem>> ObtenerReglasAsync()
    {
        var alertas = DatosPrueba.Alertas;

        var reglas = DatosPrueba.Reglas
            .OrderByDescending(r => r.DiasAnticipacion)
            .Select(r => new ReglaAlertaItem
            {
                IdRegla = r.IdRegla,
                DiasAnticipacion = r.DiasAnticipacion,
                Activo = r.IsActivo,
                FechaRegistro = FechasRegistro.GetValueOrDefault(r.IdRegla, DateTime.Today.AddMonths(-6)),
                AlertasEnviadas = alertas.Count(a => a.IdRegla == r.IdRegla)
            })
            .ToList();

        return Task.FromResult(reglas);
    }

    public Task<ResultadoOperacion> CrearReglaAsync(int diasAnticipacion)
    {
        // 1. Rango válido
        if (diasAnticipacion is < 1 or > DiasMaximos)
            return Resultado(ResultadoOperacion.Error($"Los días deben estar entre 1 y {DiasMaximos}."));

        // 2. No se repiten los días (en la BD: UQ_ReglaAlerta_Dias)
        var existente = DatosPrueba.Reglas.FirstOrDefault(r => r.DiasAnticipacion == diasAnticipacion);
        if (existente is not null)
            return Resultado(ResultadoOperacion.Error(existente.IsActivo
                ? $"Ya existe una regla de {diasAnticipacion} días."
                : $"Ya existe una regla de {diasAnticipacion} días desactivada: actívala."));

        // 3. Guardar
        var id = DatosPrueba.Reglas.Count == 0 ? 1 : DatosPrueba.Reglas.Max(r => r.IdRegla) + 1;
        DatosPrueba.Reglas.Add(new DatosPrueba.ReglaAlerta(id, diasAnticipacion, true));
        FechasRegistro[id] = DateTime.Now;

        return Resultado(ResultadoOperacion.Ok($"Se creó la regla: se avisará {diasAnticipacion} días antes del vencimiento."));
    }

    public Task<ResultadoOperacion> CambiarEstadoAsync(int idRegla, bool activo)
    {
        var indice = DatosPrueba.Reglas.FindIndex(r => r.IdRegla == idRegla);
        if (indice < 0)
            return Resultado(ResultadoOperacion.Error("La regla ya no existe."));

        // Los registros son inmutables: se reemplaza por una copia con el nuevo estado
        var regla = DatosPrueba.Reglas[indice] with { IsActivo = activo };
        DatosPrueba.Reglas[indice] = regla;

        return Resultado(ResultadoOperacion.Ok(activo
            ? $"Se activó la regla de {regla.DiasAnticipacion} días."
            : $"Se desactivó la regla de {regla.DiasAnticipacion} días. Ya no se enviarán esas alertas."));
    }

    private static Task<ResultadoOperacion> Resultado(ResultadoOperacion r) => Task.FromResult(r);
}
