// ============================================================
// UsuariosViewModel
// Administración de usuarios del portal (tabla UsuarioPortal).
// El administrador crea usuarios, los activa o desactiva y
// desbloquea cuentas bloqueadas por intentos fallidos.
// ============================================================

namespace PortalAutoatencion.Web.Models.Usuarios;

public class UsuariosViewModel
{
    public List<UsuarioItem> Items { get; set; } = [];
    public int Total { get; set; }                  // sin filtros

    public int TotalEmpresas { get; set; }          // total de empresas registradas en el padrón
    public string? Buscar { get; set; }
    public string? Perfil { get; set; }
    public List<EmpresaItem> Empresas { get; set; } = [];   // para el formulario
    public int IdUsuarioSesion { get; set; }        // no puede desactivarse a sí mismo
}

public class UsuarioItem
{
    public int IdUsuarioPortal { get; set; }
    public string Nombres { get; set; } = "";
    public string Apellidos { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Perfil { get; set; } = "";
    public string? Empresa { get; set; }            // solo clientes
    public bool Activo { get; set; }
    public DateTime? BloqueadoHasta { get; set; }

    public string NombreCompleto => $"{Nombres} {Apellidos}";
    public string Iniciales => $"{Nombres.FirstOrDefault()}{Apellidos.FirstOrDefault()}".ToUpper();
    public bool Bloqueado => BloqueadoHasta > HoraLocal.Ahora();
}

public record EmpresaItem(int IdCliente, string Nombre);

public class NuevoUsuarioForm
{
    public string? Nombres { get; set; }
    public string? Apellidos { get; set; }
    public string? Correo { get; set; }
    public string? Perfil { get; set; }
    public int? IdCliente { get; set; }             // obligatorio si el perfil es Cliente
}
