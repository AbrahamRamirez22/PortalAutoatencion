// ============================================================
// GestionCitasAdminTests
// PU-04 · Acciones permitidas según el estado de la cita
// Trazabilidad: CU07 Gestionar citas · RN01–RN06 (flujo de revisión
// y atención; estados terminales inmutables) · CU06 A9 (cancelación)
// Prueba las reglas de CitaFila:
//  - PuedeRevisar  (aprobar / rechazar): solo Pendiente.
//  - PuedeAtender  (Atendida / No asistió): solo Aprobada y con
//                  fecha de hoy o pasada.
//  - PuedeCancelar: Pendiente o Aprobada, y la cita aún no llega.
// Las fechas se arman con HoraPeru.Hoy ± días, igual que el portal.
// ============================================================

using Moq;
using PortalAutoatencion.Tests.Infraestructura;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Citas;
using PortalAutoatencion.Web.Services;
using PortalAutoatencion.Web.Services.Sql;

namespace PortalAutoatencion.Tests.Unit;

public class GestionCitasAdminTests
{
    // Crea una cita a "dias" de hoy (negativo = pasada, positivo = futura)
    private static CitaFila Cita(string estado, int dias) => new()
    {
        Estado = estado,
        Fecha = HoraPeru.Hoy.AddDays(dias),
        HoraInicio = new TimeSpan(9, 0, 0),
        HoraFin = new TimeSpan(10, 0, 0)
    };

    // --- 1) Revisar (aprobar / rechazar) ---
    [Theory]
    [InlineData(EstadoCita.Pendiente, true)]
    [InlineData(EstadoCita.Aprobada, false)]
    [InlineData(EstadoCita.Rechazada, false)]   // terminal
    [InlineData(EstadoCita.Atendida, false)]    // terminal
    [InlineData(EstadoCita.Cancelada, false)]   // terminal
    [InlineData(EstadoCita.NoAsistio, false)]   // terminal
    public void PuedeRevisar_SegunEstado_SoloPendiente(string estado, bool esperado)
    {
        // Arrange
        var cita = Cita(estado, 3);

        // Act + Assert
        Assert.Equal(esperado, cita.PuedeRevisar);
    }

    // --- 2) Atender (Atendida / No asistió) ---
    [Theory]
    [InlineData(EstadoCita.Aprobada, 0, true)]     // aprobada y es hoy
    [InlineData(EstadoCita.Aprobada, -2, true)]    // aprobada y ya pasó
    [InlineData(EstadoCita.Aprobada, 1, false)]    // borde: es mañana (futura)
    [InlineData(EstadoCita.Pendiente, 0, false)]   // aún no se aprueba
    [InlineData(EstadoCita.Atendida, 0, false)]    // terminal
    [InlineData(EstadoCita.Rechazada, 0, false)]   // terminal
    public void PuedeAtender_EstadoYFecha_SoloAprobadaNoFutura(string estado, int dias, bool esperado)
    {
        // Arrange
        var cita = Cita(estado, dias);

        // Act + Assert
        Assert.Equal(esperado, cita.PuedeAtender);
    }

    // --- 3) Cancelar ---
    [Theory]
    [InlineData(EstadoCita.Pendiente, 5, true)]    // pendiente y futura
    [InlineData(EstadoCita.Aprobada, 1, true)]     // aprobada y es mañana
    [InlineData(EstadoCita.Aprobada, -1, false)]   // ya pasó
    [InlineData(EstadoCita.Atendida, 5, false)]    // terminal
    [InlineData(EstadoCita.Rechazada, 5, false)]   // terminal
    [InlineData(EstadoCita.Cancelada, 5, false)]   // ya cancelada
    public void PuedeCancelar_EstadoYFecha_SoloPendienteOAprobadaFutura(string estado, int dias, bool esperado)
    {
        // Arrange
        var cita = Cita(estado, dias);

        // Act + Assert
        Assert.Equal(esperado, cita.PuedeCancelar);
    }

    // ============================================================
    // PU-18 · Días de la semana de las franjas de atención
    // Trazabilidad: CU06 A3 (días sin franjas configuradas)
    //               · Módulo 3.12 Capacidad de atención
    // Prueba DiasSemana (lunes = 1 ... domingo = 7, formato ISO) y
    // CapacidadViewModel.DelDia: solo las franjas de ese día, por hora.
    // ============================================================
    [Theory]
    [InlineData(2026, 12, 7, 1)]    // lunes
    [InlineData(2026, 12, 12, 6)]   // sábado
    [InlineData(2026, 12, 13, 7)]   // borde: domingo es 7, no 0
    public void DeFecha_Fecha_DevuelveDiaISO(int anio, int mes, int dia, int esperado)
    {
        // Act + Assert
        Assert.Equal(esperado, PortalAutoatencion.Web.Models.Capacidad.DiasSemana.DeFecha(new DateTime(anio, mes, dia)));
    }

    [Theory]
    [InlineData(1, "Lunes")]
    [InlineData(7, "Domingo")]
    [InlineData(0, "")]   // fuera de rango
    [InlineData(8, "")]   // fuera de rango
    public void Nombre_NumeroDeDia_DevuelveNombre(int dia, string esperado)
    {
        // Act + Assert
        Assert.Equal(esperado, PortalAutoatencion.Web.Models.Capacidad.DiasSemana.Nombre(dia));
    }

    [Fact]
    public void DelDia_FranjasDeVariosDias_SoloLasDelDiaOrdenadasPorHora()
    {
        // Arrange: lunes 14:00 y 08:00, martes 10:00
        var modelo = new PortalAutoatencion.Web.Models.Capacidad.CapacidadViewModel
        {
            Franjas =
            [
                new() { IdFranjaHoraria = 1, DiaSemana = 1, HoraInicio = new TimeSpan(14, 0, 0) },
                new() { IdFranjaHoraria = 2, DiaSemana = 2, HoraInicio = new TimeSpan(10, 0, 0) },
                new() { IdFranjaHoraria = 3, DiaSemana = 1, HoraInicio = new TimeSpan(8, 0, 0) },
            ]
        };

        // Act
        var lunes = modelo.DelDia(1).Select(f => f.IdFranjaHoraria);
        var domingo = modelo.DelDia(7);

        // Assert
        Assert.Equal(new[] { 3, 1 }, lunes);   // 08:00 antes que 14:00
        Assert.Empty(domingo);                  // día sin franjas
    }
    // ============================================================
    // PU-35 · Revisión y atención de citas por Operaciones en BD
    // Trazabilidad: CU07 Gestionar citas · transiciones válidas
    //               (Pendiente → Aprobada → Atendida / Rechazada)
    // Prueba CitaServiceSql.CambiarEstadoAsync contra SQLite.
    // ============================================================
    [Fact]
    public async Task CambiarEstadoAsync_TransicionesValidasEInvalidas_ActualizaSoloCuandoCorresponde()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        var usuarioCliente = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "cli.flujo@demo.test", Perfiles.Cliente, cliente.IdCliente);
        var operador = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "ope.flujo@demo.test", Perfiles.OperadorAlmacen, idCliente: null);

        var hoyPeru = HoraPeru.Ahora.Date;
        var fechaFutura = hoyPeru.AddDays(2);
        var fechaHoyDateOnly = DateOnly.FromDateTime(hoyPeru);
        var fechaFuturaDateOnly = DateOnly.FromDateTime(fechaFutura);

        var franjaFutura = SembradorDatosPruebas.CrearFranjaHoraria(
            fabrica.Contexto, SembradorDatosPruebas.ObtenerDiaSemanaIso(fechaFutura));
        var franjaHoy = SembradorDatosPruebas.CrearFranjaHoraria(
            fabrica.Contexto, SembradorDatosPruebas.ObtenerDiaSemanaIso(hoyPeru),
            new TimeOnly(0, 0), new TimeOnly(1, 0));

        var citaParaAprobar = SembradorDatosPruebas.CrearCita(
            fabrica.Contexto, cliente.IdCliente, usuarioCliente.IdUsuarioPortal, franjaFutura.IdFranjaHoraria,
            fechaFuturaDateOnly, EstadoCita.Pendiente, "APR-100", codigo: "CIT-00000100");
        var citaParaAtender = SembradorDatosPruebas.CrearCita(
            fabrica.Contexto, cliente.IdCliente, usuarioCliente.IdUsuarioPortal, franjaHoy.IdFranjaHoraria,
            fechaHoyDateOnly, EstadoCita.Aprobada, "ATE-150", codigo: "CIT-00000150");
        var citaParaRechazar = SembradorDatosPruebas.CrearCita(
            fabrica.Contexto, cliente.IdCliente, usuarioCliente.IdUsuarioPortal, franjaFutura.IdFranjaHoraria,
            fechaFuturaDateOnly, EstadoCita.Pendiente, "REC-200", codigo: "CIT-00000200");

        var servicio = new CitaServiceSql(fabrica.Contexto, new Mock<IBitacoraService>().Object);

        // Act
        var aprobada = await servicio.CambiarEstadoAsync(citaParaAprobar.IdCita, EstadoCita.Aprobada, operador.IdUsuarioPortal, null);
        var atendida = await servicio.CambiarEstadoAsync(citaParaAtender.IdCita, EstadoCita.Atendida, operador.IdUsuarioPortal, null);
        var rechazoSinMotivo = await servicio.CambiarEstadoAsync(citaParaRechazar.IdCita, EstadoCita.Rechazada, operador.IdUsuarioPortal, "   ");
        var rechazoValido = await servicio.CambiarEstadoAsync(citaParaRechazar.IdCita, EstadoCita.Rechazada, operador.IdUsuarioPortal, "Documentación incompleta");
        var aprobarYaRechazada = await servicio.CambiarEstadoAsync(citaParaRechazar.IdCita, EstadoCita.Aprobada, operador.IdUsuarioPortal, null);

        // Assert
        Assert.True(aprobada.Exito, aprobada.Mensaje);
        Assert.True(atendida.Exito, atendida.Mensaje);
        Assert.False(rechazoSinMotivo.Exito);
        Assert.True(rechazoValido.Exito, rechazoValido.Mensaje);
        Assert.False(aprobarYaRechazada.Exito);

        var bdAprobada = await fabrica.Contexto.Cita.FindAsync(citaParaAprobar.IdCita);
        var bdAtendida = await fabrica.Contexto.Cita.FindAsync(citaParaAtender.IdCita);
        var bdRechazada = await fabrica.Contexto.Cita.FindAsync(citaParaRechazar.IdCita);
        Assert.Equal(EstadoCita.Aprobada, bdAprobada!.Estado);
        Assert.Equal(EstadoCita.Atendida, bdAtendida!.Estado);
        Assert.Equal(EstadoCita.Rechazada, bdRechazada!.Estado);
        Assert.Equal("Documentación incompleta", bdRechazada.MotivoRechazo);
        Assert.Equal(operador.IdUsuarioPortal, bdRechazada.IdUsuarioRevisa);
    }

    // ============================================================
    // PU-36 · Regresión Bug #4 (límite de 250 caracteres en motivo)
    // ============================================================
    [Fact(Skip = "Bug #4 pendiente: CitaServiceSql.CambiarEstadoAsync no valida el límite máximo de 250 caracteres en MotivoRechazo antes de guardar.")]
    public async Task CambiarEstadoAsync_MotivoRechazoMayorA250Caracteres_DebeDevolverError()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        var usuarioCliente = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "cli.bug4@demo.test", Perfiles.Cliente, cliente.IdCliente);
        var operador = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "ope.bug4@demo.test", Perfiles.OperadorAlmacen, idCliente: null);

        var fechaFutura = HoraPeru.Ahora.Date.AddDays(2);
        var franja = SembradorDatosPruebas.CrearFranjaHoraria(
            fabrica.Contexto, SembradorDatosPruebas.ObtenerDiaSemanaIso(fechaFutura));
        var cita = SembradorDatosPruebas.CrearCita(
            fabrica.Contexto, cliente.IdCliente, usuarioCliente.IdUsuarioPortal, franja.IdFranjaHoraria,
            DateOnly.FromDateTime(fechaFutura), EstadoCita.Pendiente, "BUG-400");

        var servicio = new CitaServiceSql(fabrica.Contexto, new Mock<IBitacoraService>().Object);
        var motivoLargo = new string('X', 251);

        // Act
        var resultado = await servicio.CambiarEstadoAsync(cita.IdCita, EstadoCita.Rechazada, operador.IdUsuarioPortal, motivoLargo);

        // Assert
        Assert.False(resultado.Exito);
        var citaEnBd = await fabrica.Contexto.Cita.FindAsync(cita.IdCita);
        Assert.Equal(EstadoCita.Pendiente, citaEnBd!.Estado);
    }

}
