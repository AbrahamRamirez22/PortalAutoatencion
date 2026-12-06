// ============================================================
// CapacidadServiceSql.cs
// Implementación real con Entity Framework Core / SQL Server
// para la configuración de capacidad en muelle (OE4).
// Tablas: FranjaHoraria y ExcepcionFranjaHoraria.
// ============================================================

using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Capacidad;

namespace PortalAutoatencion.Web.Services.Sql;

public class CapacidadServiceSql : ICapacidadService
{
    private readonly PortalDbContext _context;
    private readonly IBitacoraService _bitacoraService;
    private const int CapacidadMaxima = 20;

    public CapacidadServiceSql(PortalDbContext context, IBitacoraService bitacoraService)
    {
        _context = context;
        _bitacoraService = bitacoraService;
    }

    // ============================================================
    // Horario semanal
    // ============================================================

    public async Task<List<FranjaHorariaItem>> ObtenerFranjasAsync()
    {
        var franjas = await _context.Set<FranjaHorarium>()
            .AsNoTracking()
            .OrderBy(f => f.DiaSemana)
            .ThenBy(f => f.HoraInicio)
            .ToListAsync();

        return franjas.Select(f => new FranjaHorariaItem
        {
            IdFranjaHoraria = f.IdFranjaHoraria,
            DiaSemana = f.DiaSemana,
            HoraInicio = f.HoraInicio.ToTimeSpan(),
            HoraFin = f.HoraFin.ToTimeSpan(),
            Capacidad = f.Capacidad
        }).ToList();
    }

    public async Task<ResultadoOperacion> CrearFranjaAsync(NuevaFranjaForm datos)
    {
        // 1. Validaciones de negocio
        if (datos.DiaSemana is < 1 or > 7)
            return ResultadoOperacion.Error("Elige el día de la semana.");
        if (datos.HoraInicio is null || datos.HoraFin is null)
            return ResultadoOperacion.Error("Ingresa la hora de inicio y la de fin.");
        if (datos.HoraFin <= datos.HoraInicio)
            return ResultadoOperacion.Error("La hora de fin debe ser posterior a la de inicio.");
        if (datos.Capacidad is < 1 or > CapacidadMaxima)
            return ResultadoOperacion.Error($"La capacidad debe estar entre 1 y {CapacidadMaxima}.");

        // 2. Conversión a tipos de la entidad (TimeOnly y byte)
        var inicio = TimeOnly.FromTimeSpan(datos.HoraInicio.Value);
        var fin = TimeOnly.FromTimeSpan(datos.HoraFin.Value);
        byte dia = (byte)datos.DiaSemana;

        // 3. Control de solapamiento horario en el mismo día
        var cruce = await _context.Set<FranjaHorarium>()
            .AnyAsync(f => f.DiaSemana == dia && inicio < f.HoraFin && fin > f.HoraInicio);

        if (cruce)
            return ResultadoOperacion.Error("Esa franja se cruza con otra del mismo día.");

        // 4. Persistencia
        var nuevaFranja = new FranjaHorarium
        {
            DiaSemana = dia,
            HoraInicio = inicio,
            HoraFin = fin,
            Capacidad = datos.Capacidad
        };

        _context.FranjaHoraria.Add(nuevaFranja);
        await _context.SaveChangesAsync();

        //
        await _bitacoraService.CrearBitacoraAsync("Agregar franja horaria", "Capacidad de Atención", "FranjaHoraria", nuevaFranja.IdFranjaHoraria.ToString(), "Exitoso", $"Franja creada para el {DiasSemana.Nombre(datos.DiaSemana).ToLower()} de {datos.HoraInicio.Value:hh\\:mm} a {datos.HoraFin.Value:hh\\:mm} con capacidad de {datos.Capacidad}.");
        //
        return ResultadoOperacion.Ok($"Se agregó la franja del {DiasSemana.Nombre(datos.DiaSemana).ToLower()} de {datos.HoraInicio.Value:hh\\:mm} a {datos.HoraFin.Value:hh\\:mm}.");
    }

    public async Task<ResultadoOperacion> CambiarCapacidadAsync(int idFranjaHoraria, int capacidad)
    {
        if (capacidad is < 0 or > CapacidadMaxima)
            return ResultadoOperacion.Error($"La capacidad debe estar entre 0 y {CapacidadMaxima}.");

        var franja = await _context.Set<FranjaHorarium>().FindAsync(idFranjaHoraria);
        if (franja is null)
        {

            //
            await _bitacoraService.CrearBitacoraAsync("Cambiar Capacidad", "Capacidad de Atención", "FranjaHoraria", "", "Fallido", $"No se encontró la franja con ID {idFranjaHoraria}");
            //
            return ResultadoOperacion.Error("La franja ya no existe.");
        }

        franja.Capacidad = capacidad;
        await _context.SaveChangesAsync();
        //
        await _bitacoraService.CrearBitacoraAsync("Cambiar Capacidad", "Capacidad de Atención", "FranjaHoraria", franja.IdFranjaHoraria.ToString(), "Exitoso", $"Se cambió la capacidad de la franja del {DiasSemana.Nombre(franja.DiaSemana).ToLower()} de {franja.HoraInicio:hh\\:mm} a {franja.HoraFin:hh\\:mm} a {capacidad}.");
        //

        return ResultadoOperacion.Ok("Se actualizó la capacidad de la franja.");
    }

    public async Task<ResultadoOperacion> EliminarFranjaAsync(int idFranjaHoraria)
    {
        var franja = await _context.Set<FranjaHorarium>().FindAsync(idFranjaHoraria);
        if (franja is null)
        {
            //
            await _bitacoraService.CrearBitacoraAsync("Eliminar Franja", "Capacidad de Atención", "FranjaHoraria", idFranjaHoraria.ToString(), "Fallido", $"La Franja a eliminar no existe con ID {idFranjaHoraria}");
            //
            return ResultadoOperacion.Error("La franja ya no existe.");
        }


        // Integridad referencial con citas existentes
        var tieneCitas = await _context.Set<Citum>().AnyAsync(c => c.IdFranjaHoraria == idFranjaHoraria);
        if (tieneCitas)
        {
            //
            await _bitacoraService.CrearBitacoraAsync("Eliminar Franja", "Capacidad de Atención", "FranjaHoraria", idFranjaHoraria.ToString(), "Fallido", "La franja tiene citas registradas.");
            //
            return ResultadoOperacion.Error("La franja tiene citas registradas. Puedes ponerle capacidad 0 para cerrarla.");
        }


        // Eliminar excepciones asociadas antes de suprimir la franja
        var excepciones = await _context.Set<ExcepcionFranjaHorarium>()
            .Where(e => e.IdFranjaHoraria == idFranjaHoraria)
            .ToListAsync();

        if (excepciones.Count > 0)
        {
            string idsExcepciones = "";
            foreach (var item in excepciones)
            {
                idsExcepciones += item.IdExcepcion + ", ";
            }
            _context.Set<ExcepcionFranjaHorarium>().RemoveRange(excepciones);
            //
            await _bitacoraService.CrearBitacoraAsync("Eliminar Excepción de franja", "Capacidad de Atención", "FranjaHoraria", idsExcepciones.TrimEnd(',', ' '), "Exitoso", "Se eliminan las excepciones asociadas a la franja con id " + idFranjaHoraria + " a eliminar");
            //
        }

        _context.Set<FranjaHorarium>().Remove(franja);
        await _context.SaveChangesAsync();

        //
        await _bitacoraService.CrearBitacoraAsync("Eliminar Franja", "Capacidad de Atención", "FranjaHoraria", idFranjaHoraria.ToString(), "Exitoso", $"Eliminación de franja horaria con ID {idFranjaHoraria}");
        //

        return ResultadoOperacion.Ok("Se eliminó la franja.");
    }


    // ============================================================
    // Excepciones por fecha
    // ============================================================

    public async Task<List<ExcepcionItem>> ObtenerExcepcionesAsync(DateTime desde)
    {
        var fechaDesde = DateOnly.FromDateTime(desde);

        var lista = await (from e in _context.Set<ExcepcionFranjaHorarium>()
                           join f in _context.Set<FranjaHorarium>() on e.IdFranjaHoraria equals f.IdFranjaHoraria
                           where e.Fecha >= fechaDesde
                           orderby e.Fecha, f.HoraInicio
                           select new
                           {
                               e.IdExcepcion,
                               e.Fecha,
                               f.HoraInicio,
                               f.HoraFin,
                               CapacidadNormal = f.Capacidad,
                               e.Capacidad,
                               e.Motivo
                           })
                           .AsNoTracking()
                           .ToListAsync();

        return lista.Select(x => new ExcepcionItem
        {
            IdExcepcion = x.IdExcepcion,
            Fecha = x.Fecha.ToDateTime(TimeOnly.MinValue),
            Franja = $"{x.HoraInicio:HH:mm} – {x.HoraFin:HH:mm}",
            CapacidadNormal = x.CapacidadNormal,
            Capacidad = x.Capacidad,
            Motivo = x.Motivo
        }).ToList();
    }

    public async Task<ResultadoOperacion> CrearExcepcionAsync(NuevaExcepcionForm datos, int idUsuarioRegistro)
    {
        // 1. Validaciones
        if (datos.Fecha is null)
            return ResultadoOperacion.Error("Elige la fecha.");

        var fechaDt = datos.Fecha.Value.Date;
        if (fechaDt < DateTime.Today)
            return ResultadoOperacion.Error("La fecha no puede ser anterior a hoy.");
        if (string.IsNullOrWhiteSpace(datos.Motivo))
            return ResultadoOperacion.Error("Escribe el motivo de la excepción.");
        if (datos.Motivo.Trim().Length > 200)
            return ResultadoOperacion.Error("El motivo admite como máximo 200 caracteres.");
        if (datos.Capacidad is < 0 or > CapacidadMaxima)
            return ResultadoOperacion.Error($"La capacidad debe estar entre 0 y {CapacidadMaxima}.");

        // 2. Coherencia del día de la semana
        var franja = await _context.Set<FranjaHorarium>().FindAsync(datos.IdFranjaHoraria);
        if (franja is null)
            return ResultadoOperacion.Error("Elige la franja.");

        var diaSemanaFecha = DiasSemana.DeFecha(fechaDt);
        if (franja.DiaSemana != diaSemanaFecha)
            return ResultadoOperacion.Error($"El {fechaDt:dd/MM/yyyy} es {DiasSemana.Nombre(diaSemanaFecha).ToLower()}: elige una franja de ese día.");

        // 3. Unicidad por franja y fecha (usando DateOnly)
        var fecha = DateOnly.FromDateTime(fechaDt);

        var yaExiste = await _context.Set<ExcepcionFranjaHorarium>()
            .AnyAsync(e => e.IdFranjaHoraria == franja.IdFranjaHoraria && e.Fecha == fecha);

        if (yaExiste)
            return ResultadoOperacion.Error("Ya hay una excepción para esa franja en esa fecha.");

        // 4. Registro con auditoría
        var excepcion = new ExcepcionFranjaHorarium
        {
            IdFranjaHoraria = franja.IdFranjaHoraria,
            Fecha = fecha,
            Capacidad = datos.Capacidad,
            Motivo = datos.Motivo.Trim(),
            IdUsuarioRegistro = idUsuarioRegistro,
            FechaRegistro = HoraLocal.Ahora()
        };

        _context.Set<ExcepcionFranjaHorarium>().Add(excepcion);
        await _context.SaveChangesAsync();
        //
        await _bitacoraService.CrearBitacoraAsync("Crear Excepción Franja", "Capacidad de Atención", "ExcepcionFranjaHoraria", excepcion.IdExcepcion.ToString() ?? "", "Exitoso", $"Registro de excepción para la franja con ID {franja.IdFranjaHoraria}");
        //
        return ResultadoOperacion.Ok($"Se registró la excepción del {fechaDt:dd/MM/yyyy}.");
    }

    public async Task<ResultadoOperacion> EliminarExcepcionAsync(int idExcepcion)
    {
        var excepcion = await _context.Set<ExcepcionFranjaHorarium>().FindAsync(idExcepcion);
        if (excepcion is null)
            return ResultadoOperacion.Error("La excepción ya no existe.");

        _context.Set<ExcepcionFranjaHorarium>().Remove(excepcion);
        await _context.SaveChangesAsync();
        //
        await _bitacoraService.CrearBitacoraAsync("Eliminar Excepción Franja", "Capacidad de Atención", "ExcepcionFranjaHoraria", excepcion.IdExcepcion.ToString() ?? idExcepcion.ToString(), "Exitoso", $"Eliminación de excepción para la franja con ID {excepcion.IdFranjaHoraria}");
        //
        return ResultadoOperacion.Ok("Se eliminó la excepción. Esa fecha vuelve a su capacidad normal.");
    }
}