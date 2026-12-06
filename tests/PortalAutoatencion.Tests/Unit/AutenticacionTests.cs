// ============================================================
// AutenticacionTests
// PU-11 · Formulario de inicio de sesión y cuenta bloqueada
// Trazabilidad: CU02 Iniciar sesión · validación de credenciales
//               y bloqueo por intentos fallidos (BloqueadoHasta)
// Prueba:
//  1) LoginViewModel: correo obligatorio y con formato válido,
//     contraseña obligatoria.
//  2) UsuarioItem.Bloqueado: la cuenta está bloqueada solo
//     mientras BloqueadoHasta sea una hora futura.
// ============================================================

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PortalAutoatencion.Tests.Infraestructura;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Services;
using PortalAutoatencion.Web.Services.Sql;
using System.ComponentModel.DataAnnotations;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Usuarios;


namespace PortalAutoatencion.Tests.Unit;

public class AutenticacionTests
{
    // --- 1) Formulario de login ---
    [Theory]
    [InlineData("cliente@alicorp.pe", "123456", true)]   // datos completos
    [InlineData("", "123456", false)]                    // sin correo
    [InlineData("cliente-alicorp.pe", "123456", false)]  // correo sin @
    [InlineData("cliente@alicorp.pe", "", false)]        // sin contraseña
    [InlineData("", "", false)]                          // todo vacío
    public void Login_CorreoYContrasena_ValidaCamposObligatorios(string correo, string password, bool esperadoValido)
    {
        // Arrange
        var modelo = new LoginViewModel { Correo = correo, Password = password };
        var errores = new List<ValidationResult>();

        // Act
        var esValido = Validator.TryValidateObject(
            modelo, new ValidationContext(modelo), errores, validateAllProperties: true);

        // Assert
        Assert.Equal(esperadoValido, esValido);
    }

    // --- 2) Cuenta bloqueada ---
    // minutos: minutos desde ahora hasta BloqueadoHasta (null = nunca se bloqueó)
    [Theory]
    [InlineData(null, false)]   // nunca se bloqueó
    [InlineData(5, true)]       // bloqueada 5 minutos más
    [InlineData(1, true)]       // borde: le queda 1 minuto
    [InlineData(-1, false)]     // borde: el bloqueo terminó hace 1 minuto
    [InlineData(-60, false)]    // bloqueo antiguo
    public void Bloqueado_SegunBloqueadoHasta_SoloSiEsFuturo(int? minutos, bool esperado)
    {
        // Arrange
        var usuario = new UsuarioItem
        {
            BloqueadoHasta = minutos is null ? null : DateTime.Now.AddMinutes(minutos.Value)
        };

        // Act + Assert
        Assert.Equal(esperado, usuario.Bloqueado);
    }

    // ============================================================
    // PU-15 · Cambio obligatorio de contraseña en el primer ingreso
    // Trazabilidad: CU02 Iniciar sesión · RequiereCambioPassword
    // Prueba CambiarPasswordViewModel: la contraseña propia que crea
    // el usuario debe cumplir las mismas reglas que al restablecer
    // (8+ caracteres, letras y números, confirmación igual).
    // ============================================================
    [Theory]
    [InlineData("Portal2026", "Portal2026", true)]
    [InlineData("abcd1234", "abcd1234", true)]     // borde: 8 caracteres
    [InlineData("abc1234", "abc1234", false)]      // borde: 7 caracteres
    [InlineData("portalweb", "portalweb", false)]  // solo letras
    [InlineData("20262026", "20262026", false)]    // solo números
    [InlineData("Portal2026", "Portal2025", false)] // confirmación distinta
    public void CambiarPassword_PrimerIngreso_ExigeMismaPolitica(string password, string confirmar, bool esperadoValido)
    {
        // Arrange
        var modelo = new CambiarPasswordViewModel { Password = password, ConfirmarPassword = confirmar };
        var errores = new List<ValidationResult>();

        // Act
        var esValido = Validator.TryValidateObject(
            modelo, new ValidationContext(modelo), errores, validateAllProperties: true);

        // Assert
        Assert.Equal(esperadoValido, esValido);
    }

    // ============================================================
    // PU-19 · Perfiles de usuario y nombre en pantalla
    // Trazabilidad: CU02 Iniciar sesión · perfiles del sistema
    //               (Administrador, Operador, Cliente — CHECK de la BD)
    // Prueba Perfiles.Nombre (texto que ve el usuario) y cómo se arma
    // el nombre completo y las iniciales del avatar.
    // ============================================================
    [Theory]
    [InlineData(Perfiles.Administrador, "Administrador de Operaciones")]
    [InlineData(Perfiles.OperadorAlmacen, "Operador de Almacén")]
    [InlineData(Perfiles.Cliente, "Cliente Depositante")]
    [InlineData("Otro", "Otro")]   // perfil desconocido: se muestra tal cual
    [InlineData(null, "")]         // sin perfil: vacío, sin error
    public void Nombre_SegunPerfil_DevuelveTextoDePantalla(string? perfil, string esperado)
    {
        // Act + Assert
        Assert.Equal(esperado, Perfiles.Nombre(perfil));
    }

    [Fact]
    public void Perfiles_ValoresGuardados_CoincidenConLaBD()
    {
        // Assert: mismo texto que el CHECK de UsuarioPortal.Perfil
        Assert.Equal("Administrador", Perfiles.Administrador);
        Assert.Equal("Operador", Perfiles.OperadorAlmacen);
        Assert.Equal("Cliente", Perfiles.Cliente);
    }

    [Fact]
    public void Usuario_NombresYApellidos_ArmaNombreEIniciales()
    {
        // Arrange
        var sesion = new UsuarioSesion { Nombres = "Ana", Apellidos = "Torres" };
        var usuario = new UsuarioItem { Nombres = "carlos", Apellidos = "perez" };

        // Act + Assert
        Assert.Equal("Ana Torres", sesion.NombreCompleto);
        Assert.Equal("carlos perez", usuario.NombreCompleto);
        Assert.Equal("CP", usuario.Iniciales);   // en mayúsculas aunque venga en minúsculas
    }

    // ============================================================
    // PU-24 · Autenticación y bloqueo por intentos fallidos en BD
    // Trazabilidad: CU02 Iniciar sesión · bloqueo tras 5 intentos,
    //               usuario/empresa deshabilitada y cambio de clave
    // Prueba AutenticacionServiceSql contra SQLite en memoria.
    // ============================================================
    private static AutenticacionServiceSql CrearServicioAutenticacion(FabricaDbContextPruebas fabrica)
    {
        var bitacoraFalsa = new Mock<IBitacoraService>();
        return new AutenticacionServiceSql(
            fabrica.Contexto,
            new HttpContextAccessor(),
            new PasswordHasher<UsuarioPortal>(),
            NullLogger<AutenticacionServiceSql>.Instance,
            bitacoraFalsa.Object);
    }

    [Fact]
    public async Task ValidarAsync_CredencialesValidas_DevuelveExitosoYReiniciaIntentos()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        var usuario = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "cliente.ok@demo.test", Perfiles.Cliente, cliente.IdCliente);
        usuario.IntentosFallidos = 3;
        await fabrica.Contexto.SaveChangesAsync();

        var servicio = CrearServicioAutenticacion(fabrica);

        // Act
        var resultado = await servicio.ValidarAsync("cliente.ok@demo.test", SembradorDatosPruebas.ClavePorDefecto);

        // Assert
        Assert.Equal(EstadoLogin.Exitoso, resultado.Estado);
        Assert.NotNull(resultado.Usuario);
        Assert.Equal(cliente.IdCliente, resultado.Usuario!.IdCliente);

        var usuarioEnBd = await fabrica.Contexto.UsuarioPortals.FindAsync(usuario.IdUsuarioPortal);
        Assert.Equal(0, usuarioEnBd!.IntentosFallidos);
        Assert.NotNull(usuarioEnBd.UltimoAcceso);
    }

    [Fact]
    public async Task ValidarAsync_CincoIntentosFallidos_BloqueaCuentaYRechazaClaveCorrecta()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        var usuario = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "bloqueo@demo.test", Perfiles.Cliente, cliente.IdCliente);
        var servicio = CrearServicioAutenticacion(fabrica);

        // Act: 4 intentos fallidos siguen devolviendo Incorrecto
        for (int intento = 1; intento < AutenticacionServiceSql.MaxIntentos; intento++)
        {
            var parcial = await servicio.ValidarAsync("bloqueo@demo.test", "ClaveMala99");
            Assert.Equal(EstadoLogin.Incorrecto, parcial.Estado);
        }

        // El 5to intento dispara el bloqueo temporal
        var quinto = await servicio.ValidarAsync("bloqueo@demo.test", "ClaveMala99");
        // Incluso con la clave correcta, sigue bloqueada
        var intentoConClaveValida = await servicio.ValidarAsync("bloqueo@demo.test", SembradorDatosPruebas.ClavePorDefecto);

        // Assert
        Assert.Equal(EstadoLogin.Bloqueado, quinto.Estado);
        Assert.Equal(EstadoLogin.Bloqueado, intentoConClaveValida.Estado);

        var usuarioEnBd = await fabrica.Contexto.UsuarioPortals.FindAsync(usuario.IdUsuarioPortal);
        Assert.NotNull(usuarioEnBd!.BloqueadoHasta);
        Assert.Equal(0, usuarioEnBd.IntentosFallidos);
    }

    [Fact]
    public async Task ValidarAsync_UsuarioOEmpresaInactiva_DevuelveDeshabilitado()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var clienteInactivo = SembradorDatosPruebas.CrearCliente(
            fabrica.Contexto, "Empresa Inactiva S.A.C.", "20100000009", portalActivo: false);
        SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "empresa.inactiva@demo.test", Perfiles.Cliente, clienteInactivo.IdCliente, activo: true);

        var clienteActivo = SembradorDatosPruebas.CrearCliente(
            fabrica.Contexto, "Empresa Activa S.A.C.", "20100000008", portalActivo: true);
        SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "usuario.inactivo@demo.test", Perfiles.Cliente, clienteActivo.IdCliente, activo: false);

        var servicio = CrearServicioAutenticacion(fabrica);

        // Act
        var resEmpresa = await servicio.ValidarAsync("empresa.inactiva@demo.test", SembradorDatosPruebas.ClavePorDefecto);
        var resUsuario = await servicio.ValidarAsync("usuario.inactivo@demo.test", SembradorDatosPruebas.ClavePorDefecto);

        // Assert
        Assert.Equal(EstadoLogin.Deshabilitado, resEmpresa.Estado);
        Assert.Equal(EstadoLogin.Deshabilitado, resUsuario.Estado);
    }

    [Fact]
    public async Task CambiarPasswordAsync_PrimerIngreso_ActualizaHashYApagaBandera()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        var usuario = SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "primer.ingreso@demo.test", Perfiles.Cliente, cliente.IdCliente,
            requiereCambioPassword: true);
        var hashAnterior = usuario.PasswordHash;
        var servicio = CrearServicioAutenticacion(fabrica);

        // Act
        var cambioExitoso = await servicio.CambiarPasswordAsync(usuario.IdUsuarioPortal, "NuevaClave2026");
        var loginNuevo = await servicio.ValidarAsync("primer.ingreso@demo.test", "NuevaClave2026");

        // Assert
        Assert.True(cambioExitoso);
        Assert.Equal(EstadoLogin.Exitoso, loginNuevo.Estado);
        Assert.False(loginNuevo.Usuario!.RequiereCambioPassword);

        var usuarioEnBd = await fabrica.Contexto.UsuarioPortals.FindAsync(usuario.IdUsuarioPortal);
        Assert.NotEqual(hashAnterior, usuarioEnBd!.PasswordHash);
        Assert.False(usuarioEnBd.RequiereCambioPassword);
    }

    // ============================================================
    // PU-25 · Regresión Bug #3 (hora de bloqueo devuelta en Lima)
    // ============================================================
    [Fact(Skip = "Bug #3 pendiente: AutenticacionServiceSql aplica ALima sobre una fecha ya en hora de Lima, restando 5 horas de más.")]
    public async Task ValidarAsync_AlBloquearCuenta_DevuelveBloqueadoHastaAQuinceMinutosEnHoraLima()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "bug3@demo.test", Perfiles.Cliente, cliente.IdCliente);
        var servicio = CrearServicioAutenticacion(fabrica);
        var ahoraLima = DateTime.UtcNow.AddHours(-5);

        // Act
        ResultadoLogin? ultimo = null;
        for (int intento = 0; intento < AutenticacionServiceSql.MaxIntentos; intento++)
        {
            ultimo = await servicio.ValidarAsync("bug3@demo.test", "ClaveMala99");
        }

        // Assert: debe quedar ~15 minutos en el futuro en hora de Lima (no 5 horas atrás)
        Assert.NotNull(ultimo?.BloqueadoHasta);
        var minutosRestantes = (ultimo!.BloqueadoHasta!.Value - ahoraLima).TotalMinutes;
        Assert.InRange(minutosRestantes, 13, 16);
    }

    // ============================================================
    // PU-26 · Regresión Bug #7 (rechazo de puerta trasera HashSimulado)
    // ============================================================
    [Fact(Skip = "Bug #7 pendiente: AutenticacionServiceSql aún acepta la clave fija '123456' cuando PasswordHash contiene 'HashSimulado'.")]
    public async Task ValidarAsync_HashSimuladoCon123456_DebeRechazarAcceso()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        SembradorDatosPruebas.CrearUsuario(
            fabrica.Contexto, "bug7@demo.test", Perfiles.Cliente, cliente.IdCliente,
            hashManual: "AQAAAA_HashSimulado_Prueba");
        var servicio = CrearServicioAutenticacion(fabrica);

        // Act
        var resultado = await servicio.ValidarAsync("bug7@demo.test", "123456");

        // Assert
        Assert.Equal(EstadoLogin.Incorrecto, resultado.Estado);
    }
}
