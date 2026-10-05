// ============================================================
// LoginViewModel
// Datos que viajan entre la pantalla de login y el controlador.
// Nombres tomados de la entidad Usuario (Tabla 7 del informe).
// ============================================================

using System.ComponentModel.DataAnnotations;

namespace PortalAutoatencion.Web.Models;

public class LoginViewModel
{
    // --- Usuario ---
    [Required(ErrorMessage = "Ingresa tu usuario.")]
    [Display(Name = "Usuario")]
    public string NombreUsuario { get; set; } = "";

    // --- Contraseña ---
    [Required(ErrorMessage = "Ingresa tu contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Password { get; set; } = "";

    // --- Mantener la sesión abierta ---
    [Display(Name = "Recordarme")]
    public bool Recordarme { get; set; }
}
