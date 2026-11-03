// ============================================================
// CitaServiceFake
// Citas en memoria (DatosPrueba) con las mismas reglas que la BD:
// - Cupo por franja: capacidad (o la de la excepción del día)
//   menos las citas Pendiente, Aprobada o Atendida.
// - Una placa no repite cita activa en la misma fecha y franja
//   (índice UX_Cita_PlacaFranja).
// - Rechazar exige motivo; revisar guarda quién y cuándo
//   (CK_Cita_Rechazo, CK_Cita_Revisor).
// El "lock" hace aquí lo que sp_getapplock hará en SQL Server:
// que dos clientes no tomen el último cupo al mismo tiempo.
// ============================================================

using PortalAutoatencion.Web.Models.Citas;
using static PortalAutoatencion.Web.Services.Fake.DatosPrueba;

namespace PortalAutoatencion.Web.Services.Fake;

public class CitaServiceFake : ICitaService
{
    // ============================================================
    // CLIENTE
    // ============================================================

    public Task<List<CitaFila>> ObtenerCitasClienteAsync(int idCliente, CitasFiltro filtro)
    {
        var citas = Filtrar(Filas().Where(c => c.IdCliente == idCliente), filtro)   // segregación por depositante
            .Select(c => c.Fila)
            .OrderByDescending(c => c.Fecha).ThenByDescending(c => c.HoraInicio)
            .ToList();
        return Task.FromResult(citas);
    }

    public Task<List<FranjaDisponible>> ObtenerFranjasAsync(DateTime fecha)
    {
        lock (Citas)
        {
            var dia = DiaSemana(fecha);
            var franjas = Franjas
                .Where(f => f.DiaSemana == dia)
                .OrderBy(f => f.HoraInicio)
                .Select(f =>
                {
                    var excepcion = Excepciones.FirstOrDefault(e => e.IdFranjaHoraria == f.IdFranjaHoraria && e.Fecha.Date == fecha.Date);
                    return new FranjaDisponible
                    {
                        IdFranjaHoraria = f.IdFranjaHoraria,
                        HoraInicio = f.HoraInicio,
                        HoraFin = f.HoraFin,
                        Capacidad = excepcion?.Capacidad ?? f.Capacidad,
                        Motivo = excepcion?.Motivo,
                        Ocupados = Ocupados(fecha, f.IdFranjaHoraria),
                        YaPaso = fecha.Date == DateTime.Today && f.HoraInicio <= DateTime.Now.TimeOfDay,
                    };
                })
                .ToList();
            return Task.FromResult(franjas);
        }
    }

    public async Task<ResultadoCita> SolicitarAsync(int idCliente, int idUsuario, NuevaCitaViewModel datos)
    {
        var fecha = datos.Fecha!.Value.Date;

        // 1. Día dentro del rango permitido
        if (fecha < DateTime.Today || fecha > DateTime.Today.AddDays(NuevaCitaViewModel.DiasMaximos))
        {
            return ResultadoCita.Error($"Solo puedes reservar desde hoy hasta {NuevaCitaViewModel.DiasMaximos} días adelante.");
        }

        // 2. Tipo de operación válido (CK_Cita_TipoOperacion)
        if (datos.TipoOperacion is not ("Ingreso" or "Despacho"))
        {
            return ResultadoCita.Error("Elige si es un ingreso o un despacho.");
        }

        var placa = datos.PlacaNormalizada();
        var franjas = await ObtenerFranjasAsync(fecha);

        lock (Citas) // reserva sin sobrecupo (en SQL: sp_getapplock por fecha y franja)
        {
            // 3. La franja existe ese día y todavía tiene cupo
            var franja = franjas.FirstOrDefault(f => f.IdFranjaHoraria == datos.IdFranjaHoraria);
            if (franja is null)
            {
                return ResultadoCita.Error("Esa franja no atiende el día elegido.");
            }
            if (franja.YaPaso)
            {
                return ResultadoCita.Error("Esa franja ya empezó. Elige otra.");
            }
            if (Ocupados(fecha, franja.IdFranjaHoraria) >= franja.Capacidad)
            {
                return ResultadoCita.Error("Esa franja se acaba de llenar. Elige otra.");
            }

            // 4. La placa no tiene otra cita activa en esa franja (UX_Cita_PlacaFranja)
            var repetida = Citas.Any(c => c.Fecha.Date == fecha && c.IdFranjaHoraria == franja.IdFranjaHoraria
                                       && c.PlacaVehiculo == placa
                                       && (c.Estado == EstadoCita.Pendiente || c.Estado == EstadoCita.Aprobada));
            if (repetida)
            {
                return ResultadoCita.Error($"El vehículo {placa} ya tiene una cita activa en esa franja.");
            }

            // 5. Registrar como Pendiente (canal Portal → cuenta para el PCL)
            var cita = new Cita
            {
                IdCita = Citas.Max(c => c.IdCita) + 1,
                IdCliente = idCliente,
                IdUsuarioRegistro = idUsuario,
                IdFranjaHoraria = franja.IdFranjaHoraria,
                Fecha = fecha,
                TipoOperacion = datos.TipoOperacion!,
                Canal = datos.Canal,
                PlacaVehiculo = placa,
                NombreConductor = datos.NombreConductor!.Trim(),
                LicenciaConductor = datos.LicenciaConductor!.Trim().ToUpperInvariant(),
                NombreEmpresaTransporte = datos.NombreEmpresaTransporte!.Trim(),
            };
            if (datos.EsExterna)
            {
                // Por correo o WhatsApp la registra Operaciones: queda aprobada (CK_Cita_Revisor)
                cita.Estado = EstadoCita.Aprobada;
                cita.IdUsuarioRevisa = idUsuario;
                cita.FechaRevision = DateTime.Now;
            }
            Citas.Add(cita);

            return ResultadoCita.Ok(datos.EsExterna
                ? $"La cita {cita.Codigo} quedó registrada y aprobada (pedida por {datos.Canal})."
                : $"Tu cita {cita.Codigo} quedó registrada. Operaciones la revisará y verás aquí si fue aprobada.", cita.Codigo);
        }
    }

    public Task<ResultadoCita> CancelarAsync(int idCliente, int idCita)
    {
        lock (Citas)
        {
            var cita = Citas.FirstOrDefault(c => c.IdCita == idCita && c.IdCliente == idCliente);
            var fila = cita is null ? null : Filas().First(f => f.Fila.IdCita == idCita).Fila;

            if (cita is null || fila is null || !fila.PuedeCancelar)
            {
                return Task.FromResult(ResultadoCita.Error("Esa cita ya no se puede cancelar."));
            }

            cita.Estado = EstadoCita.Cancelada;   // libera el cupo
            return Task.FromResult(ResultadoCita.Ok($"La cita {cita.Codigo} fue cancelada."));
        }
    }

    // ============================================================
    // OPERACIONES
    // ============================================================

    public Task<List<CitaFila>> ObtenerCitasAsync(CitasFiltro filtro)
    {
        var citas = Filtrar(Filas(), filtro)
            .Select(c => c.Fila)
            .OrderBy(c => c.Fecha).ThenBy(c => c.HoraInicio)
            .ToList();
        return Task.FromResult(citas);
    }

    public Task<ResultadoCita> CambiarEstadoAsync(int idCita, string nuevoEstado, int idUsuarioRevisa, string? motivo)
    {
        lock (Citas)
        {
            var cita = Citas.FirstOrDefault(c => c.IdCita == idCita);
            if (cita is null)
            {
                return Task.FromResult(ResultadoCita.Error("La cita no existe."));
            }

            var fila = Filas().First(f => f.Fila.IdCita == idCita).Fila;

            // Transiciones permitidas
            var permitido = nuevoEstado switch
            {
                EstadoCita.Aprobada or EstadoCita.Rechazada => fila.PuedeRevisar,
                EstadoCita.Atendida or EstadoCita.NoAsistio => fila.PuedeAtender,
                _ => false
            };
            if (!permitido)
            {
                return Task.FromResult(ResultadoCita.Error($"La cita {cita.Codigo} ya no se puede pasar a {EstadoCita.Nombre(nuevoEstado)}."));
            }

            // Rechazo con motivo (CK_Cita_Rechazo)
            if (nuevoEstado == EstadoCita.Rechazada && string.IsNullOrWhiteSpace(motivo))
            {
                return Task.FromResult(ResultadoCita.Error("Para rechazar escribe el motivo."));
            }

            cita.Estado = nuevoEstado;
            cita.MotivoRechazo = nuevoEstado == EstadoCita.Rechazada ? motivo!.Trim() : null;
            cita.IdUsuarioRevisa = idUsuarioRevisa;      // CK_Cita_Revisor
            cita.FechaRevision = DateTime.Now;

            return Task.FromResult(ResultadoCita.Ok($"Cita {cita.Codigo}: {EstadoCita.Nombre(nuevoEstado).ToLower()}."));
        }
    }

    // ============================================================
    // AYUDANTES
    // ============================================================

    // Citas que ocupan cupo en una fecha y franja
    private static int Ocupados(DateTime fecha, int idFranja) =>
        Citas.Count(c => c.Fecha.Date == fecha.Date && c.IdFranjaHoraria == idFranja
                      && EstadoCita.OcupanCupo.Contains(c.Estado));

    // Citas con su franja y cliente (JOIN Cita + FranjaHoraria + Clientes)
    private static List<(int IdCliente, CitaFila Fila)> Filas()
    {
        lock (Citas)
        {
            return (from c in Citas
                    join f in Franjas on c.IdFranjaHoraria equals f.IdFranjaHoraria
                    join cl in Clientes on c.IdCliente equals cl.IdCliente
                    select (c.IdCliente, new CitaFila
                    {
                        IdCita = c.IdCita,
                        Codigo = c.Codigo,
                        NombreCliente = cl.NombreCliente,
                        Fecha = c.Fecha,
                        HoraInicio = f.HoraInicio,
                        HoraFin = f.HoraFin,
                        TipoOperacion = c.TipoOperacion,
                        Canal = c.Canal,
                        PlacaVehiculo = c.PlacaVehiculo,
                        NombreConductor = c.NombreConductor,
                        LicenciaConductor = c.LicenciaConductor,
                        NombreEmpresaTransporte = c.NombreEmpresaTransporte,
                        Estado = c.Estado,
                        MotivoRechazo = c.MotivoRechazo,
                    }))
                   .ToList();
        }
    }

    // Filtros comunes (en SQL serán WHERE de la consulta)
    private static IEnumerable<(int IdCliente, CitaFila Fila)> Filtrar(IEnumerable<(int IdCliente, CitaFila Fila)> citas, CitasFiltro filtro)
    {
        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            citas = citas.Where(c => c.Fila.Codigo.Contains(texto, StringComparison.OrdinalIgnoreCase)
                                  || c.Fila.PlacaVehiculo.Contains(texto, StringComparison.OrdinalIgnoreCase)
                                  || c.Fila.NombreCliente.Contains(texto, StringComparison.OrdinalIgnoreCase));
        }
        if (filtro.Desde is not null) citas = citas.Where(c => c.Fila.Fecha.Date >= filtro.Desde.Value.Date);
        if (filtro.Hasta is not null) citas = citas.Where(c => c.Fila.Fecha.Date <= filtro.Hasta.Value.Date);
        if (!string.IsNullOrEmpty(filtro.Estado)) citas = citas.Where(c => c.Fila.Estado == filtro.Estado);
        return citas;
    }
}
