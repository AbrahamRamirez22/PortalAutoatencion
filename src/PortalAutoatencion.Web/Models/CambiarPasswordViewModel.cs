// ============================================================
// CambiarPasswordViewModel
// Pantalla "Crea tu propia contraseña": se muestra cuando el
// usuario entra con la contraseña temporal que le llegó al correo
// (UsuarioPortal.RequiereCambioPassword = true).
// ============================================================

using System.ComponentModel.DataAnnotations;

namespace PortalAutoatencion.Web.Models;

public class CambiarPasswordViewModel
{
    // --- Nueva contraseña: mismas reglas que al restablecer ---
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
