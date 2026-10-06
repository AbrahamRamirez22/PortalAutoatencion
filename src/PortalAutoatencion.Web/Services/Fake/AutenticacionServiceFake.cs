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
        (new UsuarioSesion { IdUsuarioPortal = 1, Nombres = "María", Apellidos = "Quispe Torres", Correo = "cliente@andinas.pe",
                             Perfil = Perfiles.Cliente, IdCliente = 1, NombreCliente = "Importaciones Andinas S.A.C." }, "123456"),

        (new UsuarioSesion { IdUsuarioPortal = 2, Nombres = "Rosa", Apellidos = "Gutiérrez Salas", Correo = "admin@operador.pe",
                             Perfil = Perfiles.Administrador }, "123456"),

        (new UsuarioSesion { IdUsuarioPortal = 3, Nombres = "Pedro", Apellidos = "Huamán Ríos", Correo = "almacen@operador.pe",
                             Perfil = Perfiles.OperadorAlmacen }, "123456"),
    ];

    // --- Validar credenciales ---
    public UsuarioSesion? Validar(string correo, string password)
    {
        var encontrado = _usuarios.FirstOrDefault(u =>
            u.Usuario.Correo.Equals(correo.Trim(), StringComparison.OrdinalIgnoreCase) &&
            u.Password == password);

        return encontrado.Usuario;
    }
}
