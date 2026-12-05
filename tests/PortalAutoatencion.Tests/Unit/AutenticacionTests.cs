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
}
