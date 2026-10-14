// ============================================================
// RecuperarViewModel
// Pantalla "¿Olvidaste tu contraseña?": solo pide el correo.
// ============================================================

using System.ComponentModel.DataAnnotations;

namespace PortalAutoatencion.Web.Models;

public class RecuperarViewModel
{
    [Required(ErrorMessage = "Ingresa tu correo.")]
    [EmailAddress(ErrorMessage = "Ingresa un correo válido.")]
    [Display(Name = "Correo electrónico")]
    public string Correo { get; set; } = "";
}
