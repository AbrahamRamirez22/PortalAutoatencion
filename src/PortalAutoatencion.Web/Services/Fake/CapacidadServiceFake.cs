// ============================================================
// CapacidadServiceFake
// Implementación de prueba de ICapacidadService.
// Trabaja sobre DatosPrueba.Franjas y DatosPrueba.Excepciones,
// así la pantalla "Solicitar cita" ve los cambios al momento.
// Los cambios se pierden al reiniciar la app.
// ============================================================

using PortalAutoatencion.Web.Models.Capacidad;

namespace PortalAutoatencion.Web.Services.Fake;

public class CapacidadServiceFake : ICapacidadService
{
    private const int CapacidadMaxima = 20;

    // ============================================================
    // Horario semanal
    // ============================================================

    public Task<List<FranjaHorariaItem>> ObtenerFranjasAsync()
    {
        var franjas = DatosPrueba.Franjas
            .OrderBy(f => f.DiaSemana).ThenBy(f => f.HoraInicio)
            .Select(f => new FranjaHorariaItem
            {
                IdFranjaHoraria = f.IdFranjaHoraria,
                DiaSemana = f.DiaSemana,
                HoraInicio = f.HoraInicio,
                HoraFin = f.HoraFin,
                Capacidad = f.Capacidad
            })
            .ToList();

        return Task.FromResult(franjas);
    }

    public Task<ResultadoOperacion> CrearFranjaAsync(NuevaFranjaForm datos)
    {
        // 1. Datos completos y coherentes
        if (datos.DiaSemana is < 1 or > 7)
            return Resultado(ResultadoOperacion.Error("Elige el día de la semana."));
        if (datos.HoraInicio is null || datos.HoraFin is null)
            return Resultado(ResultadoOperacion.Error("Ingresa la hora de inicio y la de fin."));
        if (datos.HoraFin <= datos.HoraInicio)
            return Resultado(ResultadoOperacion.Error("La hora de fin debe ser posterior a la de inicio."));
        if (datos.Capacidad is < 1 or > CapacidadMaxima)
            return Resultado(ResultadoOperacion.Error($"La capacidad debe estar entre 1 y {CapacidadMaxima}."));

        // 2. No se puede cruzar con otra franja del mismo día
        var inicio = datos.HoraInicio.Value;
        var fin = datos.HoraFin.Value;
        var cruce = DatosPrueba.Franjas.Any(f => f.DiaSemana == datos.DiaSemana && inicio < f.HoraFin && fin > f.HoraInicio);
        if (cruce)
            return Resultado(ResultadoOperacion.Error("Esa franja se cruza con otra del mismo día."));

        // 3. Guardar
        var id = DatosPrueba.Franjas.Count == 0 ? 1 : DatosPrueba.Franjas.Max(f => f.IdFranjaHoraria) + 1;
        DatosPrueba.Franjas.Add(new DatosPrueba.Franja(id, datos.DiaSemana, inicio, fin, datos.Capacidad));

        return Resultado(ResultadoOperacion.Ok($"Se agregó la franja del {DiasSemana.Nombre(datos.DiaSemana).ToLower()} de {inicio:hh\\:mm} a {fin:hh\\:mm}."));
    }

    public Task<ResultadoOperacion> CambiarCapacidadAsync(int idFranjaHoraria, int capacidad)
    {
        var indice = DatosPrueba.Franjas.FindIndex(f => f.IdFranjaHoraria == idFranjaHoraria);
        if (indice < 0)
            return Resultado(ResultadoOperacion.Error("La franja ya no existe."));
        if (capacidad is < 0 or > CapacidadMaxima)
            return Resultado(ResultadoOperacion.Error($"La capacidad debe estar entre 0 y {CapacidadMaxima}."));

        // Los registros son inmutables: se reemplaza por una copia con la nueva capacidad
        DatosPrueba.Franjas[indice] = DatosPrueba.Franjas[indice] with { Capacidad = capacidad };

        return Resultado(ResultadoOperacion.Ok("Se actualizó la capacidad de la franja."));
    }

    public Task<ResultadoOperacion> EliminarFranjaAsync(int idFranjaHoraria)
    {
        var franja = DatosPrueba.Franjas.FirstOrDefault(f => f.IdFranjaHoraria == idFranjaHoraria);
        if (franja is null)
            return Resultado(ResultadoOperacion.Error("La franja ya no existe."));

        // Si ya tiene citas no se borra (en la BD lo impide la llave foránea)
        if (DatosPrueba.Citas.Any(c => c.IdFranjaHoraria == idFranjaHoraria))
            return Resultado(ResultadoOperacion.Error("La franja tiene citas registradas. Puedes ponerle capacidad 0 para cerrarla."));

        DatosPrueba.Franjas.Remove(franja);
        DatosPrueba.Excepciones.RemoveAll(e => e.IdFranjaHoraria == idFranjaHoraria);

        return Resultado(ResultadoOperacion.Ok("Se eliminó la franja."));
    }

    // ============================================================
    // Excepciones por fecha
    // ============================================================

    public Task<List<ExcepcionItem>> ObtenerExcepcionesAsync(DateTime desde)
    {
        var excepciones =
            (from e in DatosPrueba.Excepciones
             join f in DatosPrueba.Franjas on e.IdFranjaHoraria equals f.IdFranjaHoraria
             where e.Fecha.Date >= desde.Date
             orderby e.Fecha, f.HoraInicio
             select new ExcepcionItem
             {
                 IdExcepcion = e.IdExcepcion,
                 Fecha = e.Fecha,
                 Franja = $"{f.HoraInicio:hh\\:mm} – {f.HoraFin:hh\\:mm}",
                 CapacidadNormal = f.Capacidad,
                 Capacidad = e.Capacidad,
                 Motivo = e.Motivo
             })
            .ToList();

        return Task.FromResult(excepciones);
    }

    public Task<ResultadoOperacion> CrearExcepcionAsync(NuevaExcepcionForm datos, int idUsuarioRegistro)
    {
        // 1. Datos completos
        if (datos.Fecha is null)
            return Resultado(ResultadoOperacion.Error("Elige la fecha."));
        if (datos.Fecha.Value.Date < DateTime.Today)
            return Resultado(ResultadoOperacion.Error("La fecha no puede ser anterior a hoy."));
        if (string.IsNullOrWhiteSpace(datos.Motivo))
            return Resultado(ResultadoOperacion.Error("Escribe el motivo de la excepción."));
        if (datos.Motivo.Trim().Length > 200)
            return Resultado(ResultadoOperacion.Error("El motivo admite como máximo 200 caracteres."));
        if (datos.Capacidad is < 0 or > CapacidadMaxima)
            return Resultado(ResultadoOperacion.Error($"La capacidad debe estar entre 0 y {CapacidadMaxima}."));

        // 2. La franja debe ser del mismo día de la semana que la fecha
        var fecha = datos.Fecha.Value.Date;
        var franja = DatosPrueba.Franjas.FirstOrDefault(f => f.IdFranjaHoraria == datos.IdFranjaHoraria);
        if (franja is null)
            return Resultado(ResultadoOperacion.Error("Elige la franja."));
        if (franja.DiaSemana != DiasSemana.DeFecha(fecha))
            return Resultado(ResultadoOperacion.Error($"El {fecha:dd/MM/yyyy} es {DiasSemana.Nombre(DiasSemana.DeFecha(fecha)).ToLower()}: elige una franja de ese día."));

        // 3. Una sola excepción por franja y fecha
        if (DatosPrueba.Excepciones.Any(e => e.IdFranjaHoraria == franja.IdFranjaHoraria && e.Fecha.Date == fecha))
            return Resultado(ResultadoOperacion.Error("Ya hay una excepción para esa franja en esa fecha."));

        // 4. Guardar (idUsuarioRegistro se guardará en la BD)
        var id = DatosPrueba.Excepciones.Count == 0 ? 1 : DatosPrueba.Excepciones.Max(e => e.IdExcepcion) + 1;
        DatosPrueba.Excepciones.Add(new DatosPrueba.ExcepcionFranja(id, franja.IdFranjaHoraria, fecha, datos.Capacidad, datos.Motivo.Trim()));

        return Resultado(ResultadoOperacion.Ok($"Se registró la excepción del {fecha:dd/MM/yyyy}."));
    }

    public Task<ResultadoOperacion> EliminarExcepcionAsync(int idExcepcion)
    {
        var quitadas = DatosPrueba.Excepciones.RemoveAll(e => e.IdExcepcion == idExcepcion);
        return Resultado(quitadas > 0
            ? ResultadoOperacion.Ok("Se eliminó la excepción. Esa fecha vuelve a su capacidad normal.")
            : ResultadoOperacion.Error("La excepción ya no existe."));
    }

    private static Task<ResultadoOperacion> Resultado(ResultadoOperacion r) => Task.FromResult(r);
}
