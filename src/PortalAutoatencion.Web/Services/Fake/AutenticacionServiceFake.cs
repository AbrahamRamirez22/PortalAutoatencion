// ============================================================
// AutenticacionServiceFake
// Inicio de sesión con los usuarios de DatosPrueba.
// SOLO PARA PRUEBAS: la contraseña va en texto plano; el backend
// real compara contra UsuarioPortal.PasswordHash.
//
// Reglas (columnas de UsuarioPortal):
// - IntentosFallidos: suma 1 por cada contraseña mal puesta.
// - Al llegar a MaxIntentos se llena BloqueadoHasta (+ MinutosBloqueo).
// - Si entra bien, los intentos vuelven a 0.
// ============================================================

using PortalAutoatencion.Web.Models;
using static PortalAutoatencion.Web.Services.Fake.DatosPrueba;

namespace PortalAutoatencion.Web.Services.Fake;

public class AutenticacionServiceFake : IAutenticacionService
{
    public const int MaxIntentos = 5;
    public const int MinutosBloqueo = 15;

    public Task<ResultadoLogin> ValidarAsync(string correo, string password) =>
        Task.FromResult(Validar(correo, password));

    private static ResultadoLogin Validar(string correo, string password)
    {
        lock (Usuarios)
        {
            var usuario = Buscar(correo);

            // 1. Correo que no existe → mismo mensaje que contraseña incorrecta
            if (usuario is null)
            {
                return new ResultadoLogin { Estado = EstadoLogin.Incorrecto };
            }

            // 2. Cuenta bloqueada por intentos fallidos
            if (usuario.BloqueadoHasta > DateTime.Now)
            {
                return new ResultadoLogin { Estado = EstadoLogin.Bloqueado, BloqueadoHasta = usuario.BloqueadoHasta };
            }

            // 3. Contraseña incorrecta → suma un intento (y bloquea al llegar al máximo)
            if (usuario.Password != password)
            {
                usuario.IntentosFallidos++;
                if (usuario.IntentosFallidos >= MaxIntentos)
                {
                    usuario.IntentosFallidos = 0;
                    usuario.BloqueadoHasta = DateTime.Now.AddMinutes(MinutosBloqueo);
                    return new ResultadoLogin { Estado = EstadoLogin.Bloqueado, BloqueadoHasta = usuario.BloqueadoHasta };
                }
                return new ResultadoLogin { Estado = EstadoLogin.Incorrecto };
            }

            // 4. Usuario inactivo o cliente deshabilitado en el portal (Clientes.IsPortalActivo)
            var cliente = Clientes.FirstOrDefault(c => c.IdCliente == usuario.IdCliente);
            if (!usuario.IsActivo || (cliente is not null && !cliente.IsPortalActivo))
            {
                return new ResultadoLogin { Estado = EstadoLogin.Deshabilitado };
            }

            // 5. Todo bien
            usuario.IntentosFallidos = 0;
            usuario.BloqueadoHasta = null;

            return new ResultadoLogin
            {
                Estado = EstadoLogin.Exitoso,
                Usuario = new UsuarioSesion
                {
                    IdUsuarioPortal = usuario.IdUsuarioPortal,
                    Nombres = usuario.Nombres,
                    Apellidos = usuario.Apellidos,
                    Correo = usuario.Correo,
                    Perfil = usuario.Perfil,
                    IdCliente = usuario.IdCliente,
                    NombreCliente = cliente?.NombreCliente,
                    RequiereCambioPassword = usuario.RequiereCambioPassword,
                },
            };
        }
    }

    public Task<bool> CambiarPasswordAsync(int idUsuarioPortal, string nuevaPassword)
    {
        lock (Usuarios)
        {
            var usuario = Usuarios.FirstOrDefault(u => u.IdUsuarioPortal == idUsuarioPortal);
            if (usuario is null || !usuario.IsActivo)
            {
                return Task.FromResult(false);
            }

            usuario.Password = nuevaPassword;
            usuario.RequiereCambioPassword = false;
            return Task.FromResult(true);
        }
    }

    // --- Usados también por RecuperacionServiceFake ---
    internal static UsuarioPortal? Buscar(string correo) =>
        Usuarios.FirstOrDefault(u => u.Correo.Equals(correo.Trim(), StringComparison.OrdinalIgnoreCase));

    internal static void CambiarPassword(string correo, string nuevaPassword)
    {
        lock (Usuarios)
        {
            var usuario = Buscar(correo)!;
            usuario.Password = nuevaPassword;
            usuario.IntentosFallidos = 0;   // al restablecer, también se desbloquea
            usuario.BloqueadoHasta = null;
        }
    }
}
