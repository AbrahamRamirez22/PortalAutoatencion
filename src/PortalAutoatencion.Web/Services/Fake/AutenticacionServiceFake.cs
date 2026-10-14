// ============================================================
// AutenticacionServiceFake
// Usuarios de prueba en memoria, uno por perfil.
// SOLO PARA EL PROTOTIPO: las contraseñas van en texto plano.
// Las listas son "static" para que un cambio de contraseña
// se mantenga mientras la aplicación esté corriendo.
// ============================================================

using PortalAutoatencion.Web.Models;

namespace PortalAutoatencion.Web.Services.Fake;

public class AutenticacionServiceFake : IAutenticacionService
{
    // --- Usuarios de prueba ---
    private static readonly List<UsuarioSesion> _usuarios =
    [
        new UsuarioSesion { IdUsuarioPortal = 1, Nombres = "María", Apellidos = "Quispe Torres", Correo = "cliente@andinas.pe",
                            Perfil = Perfiles.Cliente, IdCliente = 1, NombreCliente = "Importaciones Andinas S.A.C." },

        new UsuarioSesion { IdUsuarioPortal = 2, Nombres = "Rosa", Apellidos = "Gutiérrez Salas", Correo = "admin@operador.pe",
                            Perfil = Perfiles.Administrador },

        new UsuarioSesion { IdUsuarioPortal = 3, Nombres = "Pedro", Apellidos = "Huamán Ríos", Correo = "almacen@operador.pe",
                            Perfil = Perfiles.OperadorAlmacen },
    ];

    // --- Contraseñas por correo (al iniciar, todas son 123456) ---
    private static readonly Dictionary<string, string> _passwords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cliente@andinas.pe"] = "123456",
        ["admin@operador.pe"] = "123456",
        ["almacen@operador.pe"] = "123456",
    };

    // --- Validar credenciales ---
    public UsuarioSesion? Validar(string correo, string password)
    {
        correo = correo.Trim();

        lock (_passwords)
        {
            if (!_passwords.TryGetValue(correo, out var guardada) || guardada != password)
            {
                return null;
            }
        }

        return _usuarios.First(u => u.Correo.Equals(correo, StringComparison.OrdinalIgnoreCase));
    }

    // --- Usados solo por RecuperacionServiceFake ---
    internal static bool Existe(string correo)
    {
        lock (_passwords) return _passwords.ContainsKey(correo.Trim());
    }

    internal static void CambiarPassword(string correo, string nuevaPassword)
    {
        lock (_passwords) _passwords[correo.Trim()] = nuevaPassword;
    }
}
