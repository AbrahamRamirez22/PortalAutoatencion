// ============================================================
// UsuarioSesion
// Datos del usuario que inició sesión.
// Es lo que devuelve el servicio de autenticación al validar.
// ============================================================

namespace PortalAutoatencion.Web.Models;

public class UsuarioSesion
{
    public int IdUsuario { get; set; }
    public string NombreUsuario { get; set; } = "";
    public string Perfil { get; set; } = "";

    // --- Solo para clientes (null en usuarios internos) ---
    public int? IdCliente { get; set; }
    public string? RazonSocial { get; set; }
}
