// ============================================================
// AutenticacionServiceFake
// Usuarios de prueba en memoria, uno por perfil.
// SOLO PARA EL PROTOTIPO: las contraseñas van en texto plano.
// ============================================================

using PortalAutoatencion.Web.Models;

namespace PortalAutoatencion.Web.Services.Fake;

public class AutenticacionServiceFake : IAutenticacionService
{
    // --- Usuarios de prueba (contraseña de todos: 123456) ---
    private static readonly List<(UsuarioSesion Usuario, string Password)> _usuarios =
    [
        (new UsuarioSesion { IdUsuario = 1, NombreUsuario = "cliente", Perfil = Perfiles.Cliente,
                             IdCliente = 1, RazonSocial = "Importaciones Andinas S.A.C." }, "123456"),

        (new UsuarioSesion { IdUsuario = 2, NombreUsuario = "admin", Perfil = Perfiles.Administrador }, "123456"),

        (new UsuarioSesion { IdUsuario = 3, NombreUsuario = "almacen", Perfil = Perfiles.OperadorAlmacen }, "123456"),
    ];

    // --- Validar credenciales ---
    public UsuarioSesion? Validar(string nombreUsuario, string password)
    {
        var encontrado = _usuarios.FirstOrDefault(u =>
            u.Usuario.NombreUsuario.Equals(nombreUsuario, StringComparison.OrdinalIgnoreCase) &&
            u.Password == password);

        return encontrado.Usuario;
    }
}
