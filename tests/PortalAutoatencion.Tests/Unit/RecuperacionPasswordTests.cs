// ============================================================
// RecuperacionPasswordTests
// PU-02 · Política de contraseña al restablecer
// Trazabilidad: CU02.1 (Restablecer contraseña) · política de contraseña
// Prueba las reglas de RestablecerViewModel: mínimo 8 caracteres,
// con letras y números, y la confirmación debe ser igual.
// Se validan las mismas anotaciones que usa ASP.NET en el formulario.
// ============================================================

using System.ComponentModel.DataAnnotations;
using PortalAutoatencion.Web.Models;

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
}
