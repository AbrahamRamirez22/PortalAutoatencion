// ============================================================
// CitasClienteTests
// PU-03 · Normalización y formato de placa
// Trazabilidad: CU06 Solicitar cita · RN04 (placa)
// Prueba dos reglas de NuevaCitaViewModel:
//  1) PlacaNormalizada(): pasa a mayúsculas y agrega el guion
//     (abc123 → ABC-123).
//  2) El formato de placa: solo se acepta ABC-123 (con o sin guion).
// ============================================================

using Moq;
using PortalAutoatencion.Tests.Infraestructura;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Services;
using PortalAutoatencion.Web.Services.Sql;
using System.ComponentModel.DataAnnotations;
using PortalAutoatencion.Web.Models.Citas;

namespace PortalAutoatencion.Tests.Unit;

public class CitasClienteTests
{
    // --- 1) Normalización ---
    [Theory]
    [InlineData("abc123", "ABC-123")]      // minúsculas y sin guion
    [InlineData("ABC123", "ABC-123")]      // sin guion
    [InlineData("abc-123", "ABC-123")]     // minúsculas con guion
    [InlineData("ABC-123", "ABC-123")]     // ya viene bien
    [InlineData("  a1b-2c3 ", "A1B-2C3")]  // con espacios alrededor
    public void PlacaNormalizada_PlacaIngresada_DevuelveMayusculasConGuion(string ingresada, string esperada)
    {
        // Arrange
        var modelo = new NuevaCitaViewModel { PlacaVehiculo = ingresada };

        // Act
        var placa = modelo.PlacaNormalizada();

        // Assert
        Assert.Equal(esperada, placa);
    }

    // --- 2) Formato permitido ---
    [Theory]
    [InlineData("ABC-123", true)]     // formato oficial
    [InlineData("abc123", true)]      // sin guion: se acepta y luego se normaliza
    [InlineData("AB-1234", false)]    // grupos de 2 y 4
    [InlineData("ABCD-123", false)]   // demasiado larga
    [InlineData("AB-12", false)]      // demasiado corta
    [InlineData("ABC 123", false)]    // espacio en vez de guion
    [InlineData("", false)]           // vacía (obligatoria)
    public void PlacaVehiculo_Formato_SeValidaComoABC123(string placa, bool esperadoValido)
    {
        // Arrange
        var modelo = new NuevaCitaViewModel { PlacaVehiculo = placa };
        var errores = new List<ValidationResult>();
        var contexto = new ValidationContext(modelo) { MemberName = nameof(NuevaCitaViewModel.PlacaVehiculo) };

        // Act: se valida solo el campo placa
        var esValido = Validator.TryValidateProperty(modelo.PlacaVehiculo, contexto, errores);

        // Assert
        Assert.Equal(esperadoValido, esValido);
    }

    // ============================================================
    // PU-05 · Cálculo de cupos de una franja
    // Trazabilidad: CU06 Solicitar cita · RN03 (cupos)
    // ============================================================

    // --- 1) Qué estados ocupan cupo ---
    [Theory]
    [InlineData(EstadoCita.Pendiente, true)]
    [InlineData(EstadoCita.Aprobada, true)]
    [InlineData(EstadoCita.Atendida, true)]
    [InlineData(EstadoCita.Rechazada, false)]   // libera el cupo
    [InlineData(EstadoCita.Cancelada, false)]   // libera el cupo
    [InlineData(EstadoCita.NoAsistio, false)]
    public void OcupanCupo_SegunEstado_SoloPendienteAprobadaYAtendida(string estado, bool esperadoOcupa)
    {
        // Act
        var ocupa = EstadoCita.OcupanCupo.Contains(estado);

        // Assert
        Assert.Equal(esperadoOcupa, ocupa);
    }

    // --- 2) Cupos disponibles y si la franja se puede elegir ---
    [Theory]
    [InlineData(5, 2, false, 3, true)]    // quedan 3 cupos
    [InlineData(5, 4, false, 1, true)]    // borde: queda el último cupo
    [InlineData(5, 5, false, 0, false)]   // borde: franja llena
    [InlineData(5, 7, false, 0, false)]   // sobreocupada: nunca negativo
    [InlineData(0, 0, false, 0, false)]   // excepción con cierre (capacidad 0)
    [InlineData(5, 0, true, 5, false)]    // hay cupos, pero la franja ya empezó
    public void FranjaDisponible_CapacidadYOcupados_CalculaCupos(
        int capacidad, int ocupados, bool yaPaso, int esperadoDisponibles, bool esperadoSePuedeElegir)
    {
        // Arrange
        var franja = new FranjaDisponible { Capacidad = capacidad, Ocupados = ocupados, YaPaso = yaPaso };

        // Act
        var disponibles = franja.Disponibles;
        var sePuedeElegir = franja.SePuedeElegir;

        // Assert
        Assert.Equal(esperadoDisponibles, disponibles);
        Assert.Equal(esperadoSePuedeElegir, sePuedeElegir);
    }

    // ============================================================
    // PU-16 · Datos obligatorios de la solicitud de cita y canal
    // Trazabilidad: CU06 Solicitar cita · RN06 (Canal = Portal)
    //               · OE4 / indicador PCL (citas por el portal)
    // Prueba NuevaCitaViewModel: sin cualquier dato obligatorio la
    // solicitud no pasa; el canal por defecto es Portal y solo las
    // que registra Operaciones (Correo / WhatsApp) son externas.
    // ============================================================
    private static NuevaCitaViewModel SolicitudCompleta() => new()
    {
        Fecha = DateTime.Today.AddDays(3),
        IdFranjaHoraria = 1,
        TipoOperacion = "Ingreso",
        PlacaVehiculo = "ABC-123",
        NombreConductor = "Juan Pérez",
        LicenciaConductor = "Q12345678",
        NombreEmpresaTransporte = "Transportes del Sur SAC"
    };

    [Theory]
    [InlineData("")]                           // completa (ningún campo vacío)
    [InlineData("Fecha")]
    [InlineData("IdFranjaHoraria")]
    [InlineData("TipoOperacion")]
    [InlineData("PlacaVehiculo")]
    [InlineData("NombreConductor")]
    [InlineData("LicenciaConductor")]
    [InlineData("NombreEmpresaTransporte")]
    public void SolicitudCita_FaltaUnDato_NoEsValida(string campoVacio)
    {
        // Arrange: solicitud completa y se borra un campo
        var modelo = SolicitudCompleta();
        if (campoVacio != "")
            typeof(NuevaCitaViewModel).GetProperty(campoVacio)!.SetValue(modelo, null);
        var errores = new List<ValidationResult>();

        // Act
        var esValido = Validator.TryValidateObject(
            modelo, new ValidationContext(modelo), errores, validateAllProperties: true);

        // Assert: solo la completa es válida, y el error señala el campo vacío
        Assert.Equal(campoVacio == "", esValido);
        if (campoVacio != "")
            Assert.Contains(errores, e => e.MemberNames.Contains(campoVacio));
    }

    [Theory]
    [InlineData(CanalCita.Portal, false)]
    [InlineData(CanalCita.Correo, true)]
    [InlineData(CanalCita.WhatsApp, true)]
    public void Canal_SegunQuienRegistra_MarcaSiEsExterna(string canal, bool esperadoExterna)
    {
        // Arrange
        var modelo = new NuevaCitaViewModel { Canal = canal };

        // Act + Assert
        Assert.Equal(esperadoExterna, modelo.EsExterna);
    }

    [Fact]
    public void Canal_PorDefecto_EsPortal()
    {
        // Act + Assert: la solicitud del cliente nace con Canal = Portal
        Assert.Equal(CanalCita.Portal, new NuevaCitaViewModel().Canal);
    }

    // ============================================================
    // PU-32 · Disponibilidad de franjas con excepciones y cupos
    // Trazabilidad: CU06 Reservar cita · cálculo de capacidad efectiva
    //               y exclusión de citas canceladas o rechazadas
    // Prueba CitaServiceSql.ObtenerFranjasAsync contra SQLite.
    // ============================================================
    [Fact]
    public async Task ObtenerFranjasAsync_ConExcepcionYCitasEnDistintosEstados_CalculaCapacidadYOcupados()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        var usuario = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "citas.franja@demo.test", Perfiles.Cliente, cliente.IdCliente);

        var fechaFutura = HoraPeru.Ahora.Date.AddDays(2);
        var fechaDateOnly = DateOnly.FromDateTime(fechaFutura);
        var diaIso = SembradorDatosPruebas.ObtenerDiaSemanaIso(fechaFutura);

        var franja = SembradorDatosPruebas.CrearFranjaHoraria(
            fabrica.Contexto, diaIso, new TimeOnly(9, 0), new TimeOnly(10, 0), capacidad: 5);

        // Excepción reduce la capacidad de 5 a 2 para esa fecha puntual
        SembradorDatosPruebas.CrearExcepcionFranja(
            fabrica.Contexto, franja.IdFranjaHoraria, fechaDateOnly, capacidad: 2, usuario.IdUsuarioPortal, "Aforo reducido");

        // Ocupan cupo: Pendiente y Aprobada (2). No ocupan cupo: Cancelada y Rechazada.
        SembradorDatosPruebas.CrearCita(fabrica.Contexto, cliente.IdCliente, usuario.IdUsuarioPortal, franja.IdFranjaHoraria, fechaDateOnly, EstadoCita.Pendiente, "AAA-101");
        SembradorDatosPruebas.CrearCita(fabrica.Contexto, cliente.IdCliente, usuario.IdUsuarioPortal, franja.IdFranjaHoraria, fechaDateOnly, EstadoCita.Aprobada, "BBB-202");
        SembradorDatosPruebas.CrearCita(fabrica.Contexto, cliente.IdCliente, usuario.IdUsuarioPortal, franja.IdFranjaHoraria, fechaDateOnly, EstadoCita.Cancelada, "CCC-303");
        SembradorDatosPruebas.CrearCita(fabrica.Contexto, cliente.IdCliente, usuario.IdUsuarioPortal, franja.IdFranjaHoraria, fechaDateOnly, EstadoCita.Rechazada, "DDD-404");

        var servicio = new CitaServiceSql(fabrica.Contexto, new Mock<IBitacoraService>().Object);

        // Act
        var franjas = await servicio.ObtenerFranjasAsync(fechaFutura);

        // Assert
        var unica = Assert.Single(franjas);
        Assert.Equal(2, unica.Capacidad);
        Assert.Equal(2, unica.Ocupados);
        Assert.Equal("Aforo reducido", unica.Motivo);
        Assert.False(unica.YaPaso);
    }

    // ============================================================
    // PU-33 · Solicitud de cita, cupo máximo, placa duplicada y canal
    // Trazabilidad: CU06 Reservar cita · RN de rango de fechas,
    //               límite de capacidad, placa única y canal externo (OE4)
    // Prueba CitaServiceSql.SolicitarAsync contra SQLite.
    // ============================================================
    private static NuevaCitaViewModel CrearModeloCitaValida(
        DateTime fecha,
        int idFranja,
        string placa = "ABC-123",
        string tipoOperacion = "Ingreso",
        string canal = "Portal") => new()
        {
            Fecha = fecha,
            IdFranjaHoraria = idFranja,
            TipoOperacion = tipoOperacion,
            Canal = canal,
            PlacaVehiculo = placa,
            NombreConductor = "Luis Mendoza",
            LicenciaConductor = "q45678912",
            NombreEmpresaTransporte = "Logística Sur S.A.C."
        };

    [Fact]
    public async Task SolicitarAsync_CitaValidaPorPortal_RegistraPendienteYGrabaBitacora()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        var usuario = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "solicitar.ok@demo.test", Perfiles.Cliente, cliente.IdCliente);

        var fechaFutura = HoraPeru.Ahora.Date.AddDays(2);
        var franja = SembradorDatosPruebas.CrearFranjaHoraria(
            fabrica.Contexto, SembradorDatosPruebas.ObtenerDiaSemanaIso(fechaFutura), capacidad: 3);

        var bitacoraFalsa = new Mock<IBitacoraService>();
        var servicio = new CitaServiceSql(fabrica.Contexto, bitacoraFalsa.Object);
        var datos = CrearModeloCitaValida(fechaFutura, franja.IdFranjaHoraria, placa: "abc-123");

        // Act
        var resultado = await servicio.SolicitarAsync(cliente.IdCliente, usuario.IdUsuarioPortal, datos);

        // Assert
        Assert.True(resultado.Exito);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Codigo));

        var citaEnBd = Assert.Single(fabrica.Contexto.Cita.ToList());
        Assert.Equal(EstadoCita.Pendiente, citaEnBd.Estado);
        Assert.Equal("Q45678912", citaEnBd.LicenciaConductor);
        Assert.Null(citaEnBd.IdUsuarioRevisa);
        Assert.Single(bitacoraFalsa.Invocations);
    }

    [Fact]
    public async Task SolicitarAsync_CanalExternoWhatsApp_RegistraAprobadaAutomaticamente()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        var operador = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "operador.ext@demo.test", Perfiles.OperadorAlmacen, idCliente: null);

        var fechaFutura = HoraPeru.Ahora.Date.AddDays(2);
        var franja = SembradorDatosPruebas.CrearFranjaHoraria(
            fabrica.Contexto, SembradorDatosPruebas.ObtenerDiaSemanaIso(fechaFutura), capacidad: 3);

        var servicio = new CitaServiceSql(fabrica.Contexto, new Mock<IBitacoraService>().Object);
        var datos = CrearModeloCitaValida(fechaFutura, franja.IdFranjaHoraria, placa: "XYZ-789", canal: "WhatsApp");

        // Act
        var resultado = await servicio.SolicitarAsync(cliente.IdCliente, operador.IdUsuarioPortal, datos);

        // Assert
        Assert.True(resultado.Exito);
        var citaEnBd = Assert.Single(fabrica.Contexto.Cita.ToList());
        Assert.Equal(EstadoCita.Aprobada, citaEnBd.Estado);
        Assert.Equal(operador.IdUsuarioPortal, citaEnBd.IdUsuarioRevisa);
        Assert.NotNull(citaEnBd.FechaRevision);
    }

    [Fact]
    public async Task SolicitarAsync_FranjaLlenaOPlacaDuplicada_DevuelveErrorSinInsertar()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        var usuario = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "validaciones.cita@demo.test", Perfiles.Cliente, cliente.IdCliente);

        var fechaFutura = HoraPeru.Ahora.Date.AddDays(3);
        var diaIso = SembradorDatosPruebas.ObtenerDiaSemanaIso(fechaFutura);
        var franjaLlena = SembradorDatosPruebas.CrearFranjaHoraria(
            fabrica.Contexto, diaIso, new TimeOnly(8, 0), new TimeOnly(9, 0), capacidad: 1);
        var franjaAmplia = SembradorDatosPruebas.CrearFranjaHoraria(
            fabrica.Contexto, diaIso, new TimeOnly(10, 0), new TimeOnly(11, 0), capacidad: 5);

        var servicio = new CitaServiceSql(fabrica.Contexto, new Mock<IBitacoraService>().Object);

        // Llenar la franja de capacidad 1
        var primera = await servicio.SolicitarAsync(
            cliente.IdCliente, usuario.IdUsuarioPortal,
            CrearModeloCitaValida(fechaFutura, franjaLlena.IdFranjaHoraria, placa: "AAA-111"));
        Assert.True(primera.Exito);

        // Registrar una cita en la franja amplia para probar placa duplicada
        var enAmplia = await servicio.SolicitarAsync(
            cliente.IdCliente, usuario.IdUsuarioPortal,
            CrearModeloCitaValida(fechaFutura, franjaAmplia.IdFranjaHoraria, placa: "DUP-999"));
        Assert.True(enAmplia.Exito);

        // Act
        var intentoFranjaLlena = await servicio.SolicitarAsync(
            cliente.IdCliente, usuario.IdUsuarioPortal,
            CrearModeloCitaValida(fechaFutura, franjaLlena.IdFranjaHoraria, placa: "BBB-222"));

        var intentoPlacaDuplicada = await servicio.SolicitarAsync(
            cliente.IdCliente, usuario.IdUsuarioPortal,
            CrearModeloCitaValida(fechaFutura, franjaAmplia.IdFranjaHoraria, placa: "DUP-999"));

        // Assert
        Assert.False(intentoFranjaLlena.Exito);
        Assert.Contains("llenar", intentoFranjaLlena.Mensaje, StringComparison.OrdinalIgnoreCase);

        Assert.False(intentoPlacaDuplicada.Exito);
        Assert.Contains("DUP-999", intentoPlacaDuplicada.Mensaje);
        Assert.Equal(2, fabrica.Contexto.Cita.Count());
    }

    [Fact]
    public async Task SolicitarAsync_FechaFueraDeRangoOTipoInvalido_DevuelveError()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        var usuario = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "rango.cita@demo.test", Perfiles.Cliente, cliente.IdCliente);

        var hoyPeru = HoraPeru.Ahora.Date;
        var servicio = new CitaServiceSql(fabrica.Contexto, new Mock<IBitacoraService>().Object);

        // Act
        var ayer = await servicio.SolicitarAsync(
            cliente.IdCliente, usuario.IdUsuarioPortal,
            CrearModeloCitaValida(hoyPeru.AddDays(-1), idFranja: 1));

        var muyLejana = await servicio.SolicitarAsync(
            cliente.IdCliente, usuario.IdUsuarioPortal,
            CrearModeloCitaValida(hoyPeru.AddDays(NuevaCitaViewModel.DiasMaximos + 1), idFranja: 1));

        var tipoInvalido = await servicio.SolicitarAsync(
            cliente.IdCliente, usuario.IdUsuarioPortal,
            CrearModeloCitaValida(hoyPeru.AddDays(1), idFranja: 1, tipoOperacion: "Traslado"));

        // Assert   
        Assert.False(ayer.Exito);
        Assert.False(muyLejana.Exito);
        Assert.False(tipoInvalido.Exito);
        Assert.Empty(fabrica.Contexto.Cita.ToList());
    }

    // ============================================================
    // PU-34 · Cancelación de cita y segregación entre clientes
    // Trazabilidad: CU06 Cancelar cita · un cliente solo puede
    //               cancelar citas propias aún vigentes
    // Prueba CitaServiceSql.CancelarAsync contra SQLite.
    // ============================================================
    [Fact]
    public async Task CancelarAsync_CitaPropiaVsAjena_CancelaSoloLaDelClientePropietario()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var clienteA = SembradorDatosPruebas.CrearCliente(fabrica.Contexto, "Cliente A S.A.C.", "20100000011");
        var clienteB = SembradorDatosPruebas.CrearCliente(fabrica.Contexto, "Cliente B S.A.C.", "20100000022");
        var usuarioA = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "cliente.a@demo.test", Perfiles.Cliente, clienteA.IdCliente);

        var fechaFutura = HoraPeru.Ahora.Date.AddDays(2);
        var franja = SembradorDatosPruebas.CrearFranjaHoraria(
            fabrica.Contexto, SembradorDatosPruebas.ObtenerDiaSemanaIso(fechaFutura));

        var citaDeA = SembradorDatosPruebas.CrearCita(
            fabrica.Contexto, clienteA.IdCliente, usuarioA.IdUsuarioPortal, franja.IdFranjaHoraria,
            DateOnly.FromDateTime(fechaFutura), EstadoCita.Pendiente, "PRO-001");

        var servicio = new CitaServiceSql(fabrica.Contexto, new Mock<IBitacoraService>().Object);

        // Act: primero intenta Cliente B (debe fallar), luego Cliente A (debe cancelar)
        var intentoAjeno = await servicio.CancelarAsync(clienteB.IdCliente, citaDeA.IdCita);
        var intentoPropio = await servicio.CancelarAsync(clienteA.IdCliente, citaDeA.IdCita);

        // Assert
        Assert.False(intentoAjeno.Exito);
        Assert.True(intentoPropio.Exito);

        var citaEnBd = await fabrica.Contexto.Cita.FindAsync(citaDeA.IdCita);
        Assert.Equal(EstadoCita.Cancelada, citaEnBd!.Estado);
    }
}
