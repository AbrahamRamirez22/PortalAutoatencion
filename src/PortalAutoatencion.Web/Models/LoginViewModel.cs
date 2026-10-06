// ============================================================
// LoginViewModel
// Datos que viajan entre la pantalla de login y el controlador.
// Se ingresa con el correo (campo Correo de UsuarioPortal, Tabla 7).
// ============================================================

using System.ComponentModel.DataAnnotations;

namespace PortalAutoatencion.Web.Models;

public class LoginViewModel
{
    // --- Correo ---
    [Required(ErrorMessage = "Ingresa tu correo.")]
    [EmailAddress(ErrorMessage = "Ingresa un correo válido.")]
    [Display(Name = "Correo electrónico")]
    public string Correo { get; set; } = "";

    // --- Contraseña ---
    [Required(ErrorMessage = "Ingresa tu contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = "";

    // --- Mantener la sesión abierta ---
    [Display(Name = "Recordarme")]
    public bool Recordarme { get; set; }
}
