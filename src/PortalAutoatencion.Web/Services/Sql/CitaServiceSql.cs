using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models.Citas;

namespace PortalAutoatencion.Web.Services.Sql;

public class CitaServiceSql : ICitaService
{
    private readonly PortalDbContext _db;
    private readonly IBitacoraService _bitacoraService;

    public CitaServiceSql(PortalDbContext db, IBitacoraService bitacoraService)
    {
        _db = db;
        _bitacoraService = bitacoraService;
    }

    // ============================================================
    // CLIENTE
    // ============================================================

    public async Task<List<CitaFila>> ObtenerCitasClienteAsync(int idCliente, CitasFiltro filtro)
    {
        var consulta = _db.Cita
            .AsNoTracking()
            .Include(c => c.IdFranjaHorariaNavigation)
            .Include(c => c.IdClienteNavigation)
            .Where(c => c.IdCliente == idCliente);

        consulta = AplicarFiltros(consulta, filtro);

        var citas = await consulta
            .OrderByDescending(c => c.Fecha)
            .ThenByDescending(c => c.IdFranjaHorariaNavigation.HoraInicio)
            .ToListAsync();

        return citas.Select(MapearFila).ToList();
    }

    public async Task<List<FranjaDisponible>> ObtenerFranjasAsync(DateTime fecha)
    {
        var fechaDateOnly = DateOnly.FromDateTime(fecha.Date);
        var diaSemanaIso = (byte)(fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek);
        var ahoraPeru = HoraPeru.Ahora;

        // 1. Plantilla de franjas para ese día de la semana
        var franjas = await _db.FranjaHoraria
            .AsNoTracking()
            .Where(f => f.DiaSemana == diaSemanaIso)
            .OrderBy(f => f.HoraInicio)
            .ToListAsync();

        // 2. Excepciones puntuales para esta fecha (ej. feriados o mantenimientos)
        var excepciones = await _db.ExcepcionFranjaHoraria
            .AsNoTracking()
            .Where(e => e.Fecha == fechaDateOnly)
            .ToListAsync();

        // 3. Conteo de cupos ocupados hoy en la BD (Pendiente, Aprobada, Atendida)
        var ocupadosPorFranja = await _db.Cita
            .AsNoTracking()
            .Where(c => c.Fecha == fechaDateOnly && EstadoCita.OcupanCupo.Contains(c.Estado))
            .GroupBy(c => c.IdFranjaHoraria)
            .Select(g => new { IdFranja = g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.IdFranja, x => x.Total);

        return franjas.Select(f =>
        {
            var excepcion = excepciones.FirstOrDefault(e => e.IdFranjaHoraria == f.IdFranjaHoraria);
            var capacidadEfectiva = excepcion?.Capacidad ?? f.Capacidad;
            ocupadosPorFranja.TryGetValue(f.IdFranjaHoraria, out var ocupados);

            var horaInicioTimeSpan = f.HoraInicio.ToTimeSpan();

            return new FranjaDisponible
            {
                IdFranjaHoraria = f.IdFranjaHoraria,
                HoraInicio = horaInicioTimeSpan,
                HoraFin = f.HoraFin.ToTimeSpan(),
                Capacidad = capacidadEfectiva,
                Ocupados = ocupados,
                Motivo = excepcion?.Motivo,
                YaPaso = fecha.Date == ahoraPeru.Date && horaInicioTimeSpan <= ahoraPeru.TimeOfDay
            };
        }).ToList();
    }

    public async Task<ResultadoCita> SolicitarAsync(int idCliente, int idUsuario, NuevaCitaViewModel datos)
    {
        var fecha = datos.Fecha!.Value.Date;
        var fechaDateOnly = DateOnly.FromDateTime(fecha);
        var ahoraPeru = HoraPeru.Ahora;
        var hoyPeru = ahoraPeru.Date;

        // 1. Validaciones previas de negocio (en zona horaria de Perú)
        if (fecha < hoyPeru || fecha > hoyPeru.AddDays(NuevaCitaViewModel.DiasMaximos))
        {
            return ResultadoCita.Error($"Solo puedes reservar desde hoy hasta {NuevaCitaViewModel.DiasMaximos} días adelante.");
        }

        if (datos.TipoOperacion is not ("Ingreso" or "Despacho"))
        {
            return ResultadoCita.Error("Elige si es un ingreso o un despacho.");
        }

        var placa = datos.PlacaNormalizada();
        var idFranja = datos.IdFranjaHoraria!.Value;

        // 2. Transacción atómica con sp_getapplock para prevenir sobreventa concurrente
        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            if (_db.Database.IsSqlServer())
            {
                var recursoBloqueo = $"cita:{fecha:yyyy-MM-dd}:{idFranja}";
                await _db.Database.ExecuteSqlRawAsync(
                    "EXEC sp_getapplock @Resource = {0}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000;",
                    recursoBloqueo);
            }

            var diaSemanaIso = (byte)(fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek);

            var franja = await _db.FranjaHoraria
                .FirstOrDefaultAsync(f => f.IdFranjaHoraria == idFranja && f.DiaSemana == diaSemanaIso);

            if (franja is null)
            {
                return ResultadoCita.Error("Esa franja no atiende el día elegido.");
            }

            if (fecha == hoyPeru && franja.HoraInicio.ToTimeSpan() <= ahoraPeru.TimeOfDay)
            {
                return ResultadoCita.Error("Esa franja ya empezó. Elige otra.");
            }

            var excepcion = await _db.ExcepcionFranjaHoraria
                .FirstOrDefaultAsync(e => e.IdFranjaHoraria == idFranja && e.Fecha == fechaDateOnly);

            var capacidadFinal = excepcion?.Capacidad ?? franja.Capacidad;

            var ocupados = await _db.Cita
                .CountAsync(c => c.Fecha == fechaDateOnly
                              && c.IdFranjaHoraria == idFranja
                              && EstadoCita.OcupanCupo.Contains(c.Estado));

            if (ocupados >= capacidadFinal)
            {
                return ResultadoCita.Error("Esa franja se acaba de llenar. Elige otra.");
            }

            // 3. Verificar restricción UX_Cita_PlacaFranja (un vehículo no repite turno activo)
            var placaDuplicada = await _db.Cita
                .AnyAsync(c => c.Fecha == fechaDateOnly
                            && c.IdFranjaHoraria == idFranja
                            && c.PlacaVehiculo == placa
                            && (c.Estado == EstadoCita.Pendiente || c.Estado == EstadoCita.Aprobada));

            if (placaDuplicada)
            {
                return ResultadoCita.Error($"El vehículo {placa} ya tiene una cita activa en esa franja.");
            }

            // 4. Inserción de la entidad Cita
            var nuevaCita = new Citum
            {
                IdCliente = idCliente,
                IdUsuarioRegistro = idUsuario,
                IdFranjaHoraria = idFranja,
                Fecha = fechaDateOnly,
                TipoOperacion = datos.TipoOperacion!,
                Canal = datos.Canal, // Base del cálculo PCL del OE4 (Portal, Correo o WhatsApp)
                PlacaVehiculo = placa,
                NombreConductor = datos.NombreConductor!.Trim(),
                LicenciaConductor = datos.LicenciaConductor!.Trim().ToUpperInvariant(),
                NombreEmpresaTransporte = datos.NombreEmpresaTransporte!.Trim(),
                // Por correo o WhatsApp la registra Operaciones: queda aprobada y revisada por quien la registra
                Estado = datos.EsExterna ? EstadoCita.Aprobada : EstadoCita.Pendiente,
                IdUsuarioRevisa = datos.EsExterna ? idUsuario : null,
                FechaRevision = datos.EsExterna ? ahoraPeru : null
            };

            _db.Cita.Add(nuevaCita);
            await _db.SaveChangesAsync();

            await tx.CommitAsync();

            var codigoGenerado = nuevaCita.Codigo ?? $"CIT-{nuevaCita.IdCita:D8}";

            await RegistrarBitacora("Solicitar Cita", "Exitoso", $"Registro de cita {codigoGenerado}", nuevaCita.IdCita.ToString());

            return ResultadoCita.Ok(
                datos.EsExterna
                    ? $"La cita {codigoGenerado} quedó registrada y aprobada (pedida por {datos.Canal})."
                    : $"Tu cita {codigoGenerado} quedó registrada. Operaciones la revisará y verás aquí si fue aprobada.",
                codigoGenerado);
        }
        catch (Exception)
        {
            await tx.RollbackAsync();
            await RegistrarBitacora("Solicitar Cita", "Fallido", $"Registro de cita para {placa} en {fecha:yyyy-MM-dd} franja {idFranja}", "");
            throw;
        }
    }

    private async Task RegistrarBitacora(string accion, string resultado, string detalle, string idAfectado)
    {
        await _bitacoraService.CrearBitacoraAsync(accion, "Citas", "Cita", idAfectado, resultado, detalle);
    }

    public async Task<ResultadoCita> CancelarAsync(int idCliente, int idCita)
    {
        var cita = await _db.Cita
            .Include(c => c.IdFranjaHorariaNavigation)
            .FirstOrDefaultAsync(c => c.IdCita == idCita && c.IdCliente == idCliente);

        if (cita is null)
        {
            return ResultadoCita.Error("La cita no existe o no pertenece a tu empresa.");
        }

        var fila = MapearFila(cita);
        if (!fila.PuedeCancelar)
        {
            return ResultadoCita.Error("Esa cita ya no se puede cancelar.");
        }

        cita.Estado = EstadoCita.Cancelada;
        await _db.SaveChangesAsync();

        await _bitacoraService.CrearBitacoraAsync("Cancelar Cita", "Citas", "Cita", cita.IdCita.ToString(), "Exitoso", $"Cita {cita.Codigo} cancelada");

        return ResultadoCita.Ok($"La cita {cita.Codigo} fue cancelada.");
    }

    // ============================================================
    // OPERACIONES
    // ============================================================

    public async Task<List<CitaFila>> ObtenerCitasAsync(CitasFiltro filtro)
    {
        var consulta = _db.Cita
            .AsNoTracking()
            .Include(c => c.IdFranjaHorariaNavigation)
            .Include(c => c.IdClienteNavigation)
            .AsQueryable();

        consulta = AplicarFiltros(consulta, filtro);

        var citas = await consulta
            .OrderBy(c => c.Fecha)
            .ThenBy(c => c.IdFranjaHorariaNavigation.HoraInicio)
            .ToListAsync();

        return citas.Select(MapearFila).ToList();
    }

    public async Task<ResultadoCita> CambiarEstadoAsync(int idCita, string nuevoEstado, int idUsuarioRevisa, string? motivo)
    {
        var cita = await _db.Cita
            .Include(c => c.IdFranjaHorariaNavigation)
            .FirstOrDefaultAsync(c => c.IdCita == idCita);

        if (cita is null)
        {
            return ResultadoCita.Error("La cita no existe.");
        }

        var fila = MapearFila(cita);

        var permitido = nuevoEstado switch
        {
            EstadoCita.Aprobada or EstadoCita.Rechazada => fila.PuedeRevisar,
            EstadoCita.Atendida or EstadoCita.NoAsistio => fila.PuedeAtender,
            _ => false
        };

        if (!permitido)
        {
            return ResultadoCita.Error($"La cita {cita.Codigo} ya no se puede pasar a {EstadoCita.Nombre(nuevoEstado)}.");
        }

        if (nuevoEstado == EstadoCita.Rechazada && string.IsNullOrWhiteSpace(motivo))
        {
            return ResultadoCita.Error("Para rechazar escribe el motivo.");
        }

        //validando que el motivo no exceda 250 caracteres
        if (nuevoEstado == EstadoCita.Rechazada && motivo!.Length > 250)
        {
            return ResultadoCita.Error("El motivo no puede exceder los 250 caracteres.");
        }

        cita.Estado = nuevoEstado;
        cita.MotivoRechazo = nuevoEstado == EstadoCita.Rechazada ? motivo!.Trim() : null;
        cita.IdUsuarioRevisa = idUsuarioRevisa;
        cita.FechaRevision = HoraPeru.Ahora;

        await _db.SaveChangesAsync();

        await _bitacoraService.CrearBitacoraAsync("Cambiar estado Cita", "Citas", "Cita", cita.IdCita.ToString(), "Exitoso", $"Cita {cita.Codigo} actualizada a {EstadoCita.Nombre(nuevoEstado).ToLower()}");

        return ResultadoCita.Ok($"Cita {cita.Codigo}: {EstadoCita.Nombre(nuevoEstado).ToLower()}.");
    }

    // ============================================================
    // AYUDANTES
    // ============================================================

    private static IQueryable<Citum> AplicarFiltros(IQueryable<Citum> query, CitasFiltro filtro)
    {
        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            query = query.Where(c => (c.Codigo != null && c.Codigo.Contains(texto))
                                  || c.PlacaVehiculo.Contains(texto)
                                  || (c.IdClienteNavigation != null && c.IdClienteNavigation.NombreCliente.Contains(texto)));
        }

        if (filtro.Desde.HasValue)
        {
            var desdeDateOnly = DateOnly.FromDateTime(filtro.Desde.Value.Date);
            query = query.Where(c => c.Fecha >= desdeDateOnly);
        }

        if (filtro.Hasta.HasValue)
        {
            var hastaDateOnly = DateOnly.FromDateTime(filtro.Hasta.Value.Date);
            query = query.Where(c => c.Fecha <= hastaDateOnly);
        }

        if (!string.IsNullOrEmpty(filtro.Estado))
        {
            query = query.Where(c => c.Estado == filtro.Estado);
        }

        return query;
    }

    private static CitaFila MapearFila(Citum c) => new()
    {
        IdCita = c.IdCita,
        Codigo = c.Codigo ?? "",
        NombreCliente = c.IdClienteNavigation?.NombreCliente ?? "",
        Fecha = c.Fecha.ToDateTime(TimeOnly.MinValue),
        HoraInicio = c.IdFranjaHorariaNavigation?.HoraInicio.ToTimeSpan() ?? TimeSpan.Zero,
        HoraFin = c.IdFranjaHorariaNavigation?.HoraFin.ToTimeSpan() ?? TimeSpan.Zero,
        TipoOperacion = c.TipoOperacion ?? "",
        Canal = c.Canal ?? "",
        PlacaVehiculo = c.PlacaVehiculo ?? "",
        NombreConductor = c.NombreConductor ?? "",
        LicenciaConductor = c.LicenciaConductor ?? "",
        NombreEmpresaTransporte = c.NombreEmpresaTransporte ?? "",
        Estado = c.Estado ?? "",
        MotivoRechazo = c.MotivoRechazo
    };
}