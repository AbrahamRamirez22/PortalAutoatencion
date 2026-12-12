// ============================================================
// RecuperacionPasswordTests
// PU-02 · Política de contraseña al restablecer
// Trazabilidad: CU02.1 (Restablecer contraseña) · política de contraseña
// Prueba las reglas de RestablecerViewModel: mínimo 8 caracteres,
// con letras y números, y la confirmación debe ser igual.
// Se validan las mismas anotaciones que usa ASP.NET en el formulario.
// ============================================================

using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PortalAutoatencion.Tests.Infraestructura;
using PortalAutoatencion.Web.Controllers;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Services;
using PortalAutoatencion.Web.Services.Sql;
using System.ComponentModel.DataAnnotations;

namespace PortalAutoatencion.Tests.Unit;

public class RecuperacionPasswordTests
{
    [Theory]
    [InlineData("clave2026", "clave2026", true)]    // letras + números, 9 caracteres
    [InlineData("abcd1234", "abcd1234", true)]      // borde: exactamente 8 caracteres
    [InlineData("abc1234", "abc1234", false)]       // borde: 7 caracteres (muy corta)
    [InlineData("abcdefgh", "abcdefgh", false)]     // solo letras
    [InlineData("12345678", "12345678", false)]     // solo números
    [InlineData("clave2026", "clave2027", false)]   // la confirmación no coincide
    [InlineData("", "", false)]                     // vacía
    public void Restablecer_PoliticaDeContrasena_ValidaSegunReglas(string password, string confirmar, bool esperadoValido)
    {
        // Arrange
        var modelo = new RestablecerViewModel
        {
            Token = "token-de-prueba",
            Password = password,
            ConfirmarPassword = confirmar
        };
        var errores = new List<ValidationResult>();

        // Act
        var esValido = Validator.TryValidateObject(
            modelo, new ValidationContext(modelo), errores, validateAllProperties: true);

        // Assert
        Assert.Equal(esperadoValido, esValido);
    }

    // ============================================================
    // PU-27 · Ciclo completo de recuperación de contraseña en BD
    // Trazabilidad: CU02.1 Restablecer contraseña · hash SHA-256,
    //               anulación del token previo, uso único y desbloqueo
    // Prueba RecuperacionServiceSql contra SQLite en memoria.
    // ============================================================
    private static RecuperacionServiceSql CrearServicioRecuperacion(FabricaDbContextPruebas fabrica) =>
        new(
            fabrica.Contexto,
            new PasswordHasher<UsuarioPortal>(),
            new HttpContextAccessor(),
            NullLogger<RecuperacionServiceSql>.Instance);

    [Fact]
    public async Task GenerarTokenAsync_UsuarioActivo_GuardaHashSha256YRegistraBitacora()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        var usuario = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "recuperar@demo.test", Perfiles.Cliente, cliente.IdCliente);
        var servicio = CrearServicioRecuperacion(fabrica);

        // Act
        var token = await servicio.GenerarTokenAsync("recuperar@demo.test");

        // Assert
        Assert.False(string.IsNullOrWhiteSpace(token));

        var usuarioEnBd = await fabrica.Contexto.UsuarioPortals.FindAsync(usuario.IdUsuarioPortal);
        var hashEsperado = SHA256.HashData(Encoding.UTF8.GetBytes(token!));
        Assert.Equal(hashEsperado, usuarioEnBd!.TokenRecuperacionHash);
        Assert.NotNull(usuarioEnBd.TokenExpiracion);

        // También valida que registró el evento en Bitacora
        Assert.Contains(fabrica.Contexto.Bitacoras,
            b => b.Accion == "Solicitar recuperación" && b.Resultado == "Exitoso");
    }

    [Fact]
    public async Task GenerarTokenAsync_SegundaSolicitud_AnulaTokenAnterior()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "doble.token@demo.test", Perfiles.Cliente, cliente.IdCliente);
        var servicio = CrearServicioRecuperacion(fabrica);

        // Act
        var primerToken = await servicio.GenerarTokenAsync("doble.token@demo.test");
        var segundoToken = await servicio.GenerarTokenAsync("doble.token@demo.test");

        var estadoPrimero = await servicio.VerificarAsync(primerToken);
        var estadoSegundo = await servicio.VerificarAsync(segundoToken);

        // Assert
        Assert.Equal(EstadoToken.Invalido, estadoPrimero);
        Assert.Equal(EstadoToken.Valido, estadoSegundo);
    }

    [Fact]
    public async Task RestablecerAsync_TokenValido_CambiaClaveDesbloqueaYEsDeUnSoloUso()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        var usuario = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "restablecer@demo.test", Perfiles.Cliente, cliente.IdCliente,
            requiereCambioPassword: true);
        usuario.IntentosFallidos = 4;
        usuario.BloqueadoHasta = DateTime.UtcNow.AddMinutes(10);
        await fabrica.Contexto.SaveChangesAsync();

        var servicio = CrearServicioRecuperacion(fabrica);
        var token = await servicio.GenerarTokenAsync("restablecer@demo.test");

        // Act
        var primerUso = await servicio.RestablecerAsync(token!, "ClaveNueva2026");
        var segundoUso = await servicio.RestablecerAsync(token!, "OtraClave2026");

        // Assert
        Assert.True(primerUso);
        Assert.False(segundoUso);

        var usuarioEnBd = await fabrica.Contexto.UsuarioPortals.FindAsync(usuario.IdUsuarioPortal);
        Assert.Null(usuarioEnBd!.TokenRecuperacionHash);
        Assert.Null(usuarioEnBd.TokenExpiracion);
        Assert.Null(usuarioEnBd.BloqueadoHasta);
        Assert.Equal(0, usuarioEnBd.IntentosFallidos);
        Assert.False(usuarioEnBd.RequiereCambioPassword);
    }

    [Fact]
    public async Task Recuperar_CorreoInexistenteOInactivo_MantieneRespuestaAntiEnumeracion()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var servicioRecuperacion = CrearServicioRecuperacion(fabrica);
        var correoFalso = new Mock<IEnvioCorreoService>();
        var autenticacionFalsa = new Mock<IAutenticacionService>();

        var controlador = new CuentaController(
            autenticacionFalsa.Object,
            servicioRecuperacion,
            correoFalso.Object,
            NullLogger<CuentaController>.Instance);

        // Act
        var resultado = await controlador.Recuperar(new RecuperarViewModel { Correo = "noexiste@demo.test" });

        // Assert: siempre redirige a RecuperarEnviado y no envía correo
        var redireccion = Assert.IsType<RedirectToActionResult>(resultado);
        Assert.Equal(nameof(CuentaController.RecuperarEnviado), redireccion.ActionName);
        correoFalso.Verify(
            c => c.EnviarRecuperacionAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>()),
            Times.Never);
    }

    // ============================================================
    // PU-28 · Regresión Bug #2 (expiración exacta de 15 min en hora de Lima)
    // ============================================================
    [Fact] // Bug #2 corregido (Angelo, 7/12): el token se genera y se compara en hora de Lima
    public async Task RestablecerAsync_TokenVencidoHaceUnMinuto_DebeRechazarRestablecimiento()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        var usuario = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "bug2@demo.test", Perfiles.Cliente, cliente.IdCliente);
        var servicio = CrearServicioRecuperacion(fabrica);

        var token = await servicio.GenerarTokenAsync("bug2@demo.test");
        var usuarioEnBd = await fabrica.Contexto.UsuarioPortals.FindAsync(usuario.IdUsuarioPortal);
        usuarioEnBd!.TokenExpiracion = HoraLocal.Ahora().AddMinutes(-1);   // venció hace 1 minuto (hora de Lima, igual que el servicio)
        await fabrica.Contexto.SaveChangesAsync();

        // Act
        var estadoVerificacion = await servicio.VerificarAsync(token);
        var pudoRestablecer = await servicio.RestablecerAsync(token!, "ClaveNueva2026");

        // Assert
        Assert.Equal(EstadoToken.Vencido, estadoVerificacion);
        Assert.False(pudoRestablecer);
    }
}
