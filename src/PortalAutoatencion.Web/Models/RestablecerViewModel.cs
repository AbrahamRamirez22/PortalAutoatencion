// ============================================================
// RestablecerViewModel
// Pantalla "Crea una nueva contraseña" (se abre desde el enlace
// que llega al correo). El token viaja oculto en el formulario.
// ============================================================

using System.ComponentModel.DataAnnotations;

namespace PortalAutoatencion.Web.Models;

public class RestablecerViewModel
{
    // --- Token del enlace (campo oculto) ---
    [Required]
    public string Token { get; set; } = "";

    // --- Nueva contraseña: mínimo 8 caracteres, con letras y números ---
    [Required(ErrorMessage = "Ingresa tu nueva contraseña.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Debe tener al menos 8 caracteres.")]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Debe tener letras y números.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string Password { get; set; } = "";

    // --- Confirmación: debe ser igual a la anterior ---
    [Required(ErrorMessage = "Repite tu nueva contraseña.")]
    [Compare(nameof(Password), ErrorMessage = "Las contraseñas no coinciden.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirmar contraseña")]
    public string ConfirmarPassword { get; set; } = "";
}
