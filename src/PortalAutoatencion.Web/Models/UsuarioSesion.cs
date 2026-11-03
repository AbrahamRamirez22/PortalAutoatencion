// ============================================================
// UsuarioSesion
// Datos del usuario que inició sesión (UsuarioPortal, Tabla 7).
// Es lo que devuelve el servicio de autenticación al validar.
// ============================================================

namespace PortalAutoatencion.Web.Models;

public class UsuarioSesion
{
    public int IdUsuarioPortal { get; set; }
    public string Nombres { get; set; } = "";
    public string Apellidos { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Perfil { get; set; } = "";

    // --- Solo para clientes (null en usuarios internos) ---
    public int? IdCliente { get; set; }
    public string? NombreCliente { get; set; }

    // Entró con una contraseña temporal: debe crear la suya antes de usar el portal
    public bool RequiereCambioPassword { get; set; }

    public string NombreCompleto => $"{Nombres} {Apellidos}";
}
