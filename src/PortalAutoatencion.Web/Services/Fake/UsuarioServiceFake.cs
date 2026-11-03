// ============================================================
// UsuarioServiceFake
// Implementación de prueba de IUsuarioService.
// Trabaja sobre DatosPrueba.Usuarios: un usuario creado aquí
// puede iniciar sesión al momento. Se pierde al reiniciar.
// ============================================================

using System.Net.Mail;
using System.Security.Cryptography;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Usuarios;

namespace PortalAutoatencion.Web.Services.Fake;

public class UsuarioServiceFake : IUsuarioService
{
    private static readonly string[] PerfilesValidos = [Perfiles.Administrador, Perfiles.OperadorAlmacen, Perfiles.Cliente];

    public Task<List<UsuarioItem>> ObtenerUsuariosAsync(string? buscar, string? perfil)
    {
        var usuarios = DatosPrueba.Usuarios.AsEnumerable();

        // Filtros: texto (nombre, correo o empresa) y perfil
        if (!string.IsNullOrWhiteSpace(perfil))
            usuarios = usuarios.Where(u => u.Perfil == perfil);

        var lista = usuarios
            .Select(u => new UsuarioItem
            {
                IdUsuarioPortal = u.IdUsuarioPortal,
                Nombres = u.Nombres,
                Apellidos = u.Apellidos,
                Correo = u.Correo,
                Perfil = u.Perfil,
                Empresa = DatosPrueba.Clientes.FirstOrDefault(c => c.IdCliente == u.IdCliente)?.NombreCliente,
                Activo = u.IsActivo,
                BloqueadoHasta = u.BloqueadoHasta
            })
            .ToList();

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var texto = buscar.Trim();
            lista = lista.Where(u =>
                    u.NombreCompleto.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                    u.Correo.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                    (u.Empresa?.Contains(texto, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }

        // Internos primero, luego clientes; dentro de cada grupo por nombre
        lista = lista.OrderBy(u => u.Perfil == Perfiles.Cliente).ThenBy(u => u.NombreCompleto).ToList();
        return Task.FromResult(lista);
    }

    public Task<int> ContarUsuariosAsync() => Task.FromResult(DatosPrueba.Usuarios.Count);

    public Task<List<EmpresaItem>> ObtenerEmpresasAsync() =>
        Task.FromResult(DatosPrueba.Clientes
            .Where(c => c.IsPortalActivo)
            .OrderBy(c => c.NombreCliente)
            .Select(c => new EmpresaItem(c.IdCliente, c.NombreCliente))
            .ToList());

    public Task<ResultadoOperacion> CrearAsync(NuevoUsuarioForm datos)
    {
        var nombres = datos.Nombres?.Trim() ?? "";
        var apellidos = datos.Apellidos?.Trim() ?? "";
        var correo = datos.Correo?.Trim().ToLower() ?? "";

        // 1. Datos obligatorios y longitudes de la BD
        if (nombres.Length == 0 || apellidos.Length == 0)
            return Resultado(ResultadoOperacion.Error("Ingresa los nombres y apellidos."));
        if (nombres.Length > 100 || apellidos.Length > 100)
            return Resultado(ResultadoOperacion.Error("Los nombres y apellidos admiten como máximo 100 caracteres."));
        if (!CorreoValido(correo) || correo.Length > 150)
            return Resultado(ResultadoOperacion.Error("Ingresa un correo válido."));
        if (!PerfilesValidos.Contains(datos.Perfil))
            return Resultado(ResultadoOperacion.Error("Elige el perfil."));

        // 2. El correo no se repite (en la BD: índice único)
        if (DatosPrueba.Usuarios.Any(u => u.Correo.Equals(correo, StringComparison.OrdinalIgnoreCase)))
            return Resultado(ResultadoOperacion.Error("Ya existe un usuario con ese correo."));

        // 3. Clientes: empresa obligatoria y con portal activo. Internos: sin empresa.
        int? idCliente = null;
        if (datos.Perfil == Perfiles.Cliente)
        {
            var cliente = DatosPrueba.Clientes.FirstOrDefault(c => c.IdCliente == datos.IdCliente && c.IsPortalActivo);
            if (cliente is null)
                return Resultado(ResultadoOperacion.Error("Elige la empresa del cliente."));
            idCliente = cliente.IdCliente;
        }

        // 4. Guardar con una contraseña temporal (en la BD real se envía por correo y se pide cambiarla)
        var temporal = ContrasenaTemporal();
        DatosPrueba.Usuarios.Add(new DatosPrueba.UsuarioPortal
        {
            IdUsuarioPortal = DatosPrueba.Usuarios.Max(u => u.IdUsuarioPortal) + 1,
            IdCliente = idCliente,
            Perfil = datos.Perfil!,
            Nombres = nombres,
            Apellidos = apellidos,
            Correo = correo,
            Password = temporal,
            RequiereCambioPassword = true   // al entrar, se le pide crear su propia contraseña
        });

        return Resultado(ResultadoOperacion.Ok($"Se creó el usuario {correo}. Contraseña temporal: {temporal}"));
    }

    public Task<ResultadoOperacion> CambiarEstadoAsync(int idUsuarioPortal, bool activo)
    {
        var usuario = DatosPrueba.Usuarios.FirstOrDefault(u => u.IdUsuarioPortal == idUsuarioPortal);
        if (usuario is null)
            return Resultado(ResultadoOperacion.Error("El usuario ya no existe."));

        usuario.IsActivo = activo;
        return Resultado(ResultadoOperacion.Ok(activo
            ? $"Se activó a {usuario.Nombres} {usuario.Apellidos}."
            : $"Se desactivó a {usuario.Nombres} {usuario.Apellidos}. Ya no podrá iniciar sesión."));
    }

    public Task<ResultadoOperacion> DesbloquearAsync(int idUsuarioPortal)
    {
        var usuario = DatosPrueba.Usuarios.FirstOrDefault(u => u.IdUsuarioPortal == idUsuarioPortal);
        if (usuario is null)
            return Resultado(ResultadoOperacion.Error("El usuario ya no existe."));

        usuario.BloqueadoHasta = null;
        usuario.IntentosFallidos = 0;
        return Resultado(ResultadoOperacion.Ok($"Se desbloqueó la cuenta de {usuario.Nombres} {usuario.Apellidos}."));
    }

    // ------------------------------------------------------------
    // Ayudas
    // ------------------------------------------------------------
    private static bool CorreoValido(string correo) =>
        MailAddress.TryCreate(correo, out var direccion) && direccion.Address == correo;

    // 10 caracteres con letras y números (cumple RN09)
    private static string ContrasenaTemporal()
    {
        const string letras = "abcdefghjkmnpqrstuvwxyz";
        const string numeros = "23456789";
        var caracteres = Enumerable.Range(0, 7).Select(_ => letras[RandomNumberGenerator.GetInt32(letras.Length)])
            .Concat(Enumerable.Range(0, 3).Select(_ => numeros[RandomNumberGenerator.GetInt32(numeros.Length)]));
        return new string(caracteres.ToArray());
    }

    private static Task<ResultadoOperacion> Resultado(ResultadoOperacion r) => Task.FromResult(r);
}
