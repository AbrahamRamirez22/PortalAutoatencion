using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Usuarios;
using PortalAutoatencion.Web.Services.Security;
using System.Net.Mail;
using System.Security.Cryptography;

namespace PortalAutoatencion.Web.Services.Sql
{
    public class UsuarioServiceSql : IUsuarioService
    {
        private readonly PortalDbContext _db;
        //
        private readonly TokenRecuperacionService _tokenService;
        private static readonly string[] PerfilesValidos = [Perfiles.Administrador, Perfiles.OperadorAlmacen, Perfiles.Cliente];
        public UsuarioServiceSql(PortalDbContext db, TokenRecuperacionService tokenService)
        {
            _db = db;
            _tokenService = tokenService;
        }

        public Task<ResultadoOperacion> CambiarEstadoAsync(int idUsuarioPortal, bool activo)
        {
            throw new NotImplementedException();
        }

        public async Task<int> ContarUsuariosAsync()
        {
            return (await _db.Clientes.ToListAsync()).Count;
        }


        public async Task<ResultadoOperacion> CrearAsync(NuevoUsuarioForm datos)
        {
            var nombres = datos.Nombres?.Trim() ?? "";
            var apellidos = datos.Apellidos?.Trim() ?? "";
            var correo = datos.Correo?.Trim().ToLower() ?? "";

            // 1. Datos obligatorios y longitudes de la BD
            if (nombres.Length == 0 || apellidos.Length == 0)
                return await Resultado(ResultadoOperacion.Error("Ingresa los nombres y apellidos."));
            if (nombres.Length > 100 || apellidos.Length > 100)
                return await Resultado(ResultadoOperacion.Error("Los nombres y apellidos admiten como máximo 100 caracteres."));
            if (!CorreoValido(correo) || correo.Length > 150)
                return await Resultado(ResultadoOperacion.Error("Ingresa un correo válido."));
            if (!PerfilesValidos.Contains(datos.Perfil))
                return await Resultado(ResultadoOperacion.Error("Elige el perfil."));

            // 2. El correo no se repite (en la BD: índice único)
            if (await _db.UsuarioPortals.AnyAsync(u => u.Correo.Equals(correo, StringComparison.OrdinalIgnoreCase)))
                return await Resultado(ResultadoOperacion.Error("Ya existe un usuario con ese correo."));

            // 3. Clientes: empresa obligatoria y con portal activo. Internos: sin empresa.
            int? idCliente = null;
            if (datos.Perfil == Perfiles.Cliente)
            {
                var cliente = await _db.Clientes.FirstOrDefaultAsync(c => c.IdCliente == datos.IdCliente && c.IsPortalActivo);
                if (cliente is null)
                    return await Resultado(ResultadoOperacion.Error("Elige la empresa del cliente."));
                idCliente = cliente.IdCliente;
            }

            // 4. Guardar con una contraseña temporal (en la BD real se envía por correo y se pide cambiarla)
            var temporal = ContrasenaTemporal();
            using(var transaction = await _db.Database.BeginTransactionAsync())
            {
                try
                {
                    //crear el token y calulando el hash
                    string token = _tokenService.GenerarToken();
                    byte[] tokenHash = _tokenService.CalcularHash(token);
                    var expiracion = DateTime.UtcNow.AddMinutes(30); // Expira en 30 minutos

                    var usuario = new Entities.UsuarioPortal
                    {
                        IdCliente = idCliente,
                        Perfil = datos.Perfil!,
                        Nombres = nombres,
                        Apellidos = apellidos,
                        Correo = correo,
                        PasswordHash = "",
                        TokenExpiracion = expiracion,
                        TokenRecuperacionHash = tokenHash,
                        IsActivo=false,
                        RequiereCambioPassword=true
                    };
                    _db.UsuarioPortals.Add(usuario);
                    await _db.SaveChangesAsync();
                    await transaction.CommitAsync();

                } catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return await Resultado(ResultadoOperacion.Error($"Error al crear el usuario: {ex.Message}"));
                }
            }

            //5. Envio de correo con contraseña temporal (en la BD real se envía por correo y se pide cambiarla)


            return await Resultado(ResultadoOperacion.Ok($"Se creó el usuario {correo}. Contraseña temporal: {temporal}"));
        }

        public Task<ResultadoOperacion> DesbloquearAsync(int idUsuarioPortal)
        {
            throw new NotImplementedException();
        }

        public async Task<List<EmpresaItem>> ObtenerEmpresasAsync()
        {
            return await _db.Clientes
                .Where(c => c.IsPortalActivo)
                .OrderBy(c => c.NombreCliente)
                .Select(c => new EmpresaItem(c.IdCliente, c.NombreCliente))
                .ToListAsync();
        }

        public async Task<List<UsuarioItem>> ObtenerUsuariosAsync(string? buscar, string? perfil)
        {
            var usuarios = await _db.UsuarioPortals.ToListAsync();

            // Filtros: texto (nombre, correo o empresa) y perfil
            if (!string.IsNullOrWhiteSpace(perfil))
                usuarios = usuarios.Where(u => u.Perfil == perfil).ToList();

            var lista = usuarios
                .Select(u => new UsuarioItem
                {
                    IdUsuarioPortal = u.IdUsuarioPortal,
                    Nombres = u.Nombres,
                    Apellidos = u.Apellidos,
                    Correo = u.Correo,
                    Perfil = u.Perfil,
                    Empresa = _db.Clientes.FirstOrDefault(c => c.IdCliente == u.IdCliente)?.NombreCliente,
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
            return await Task.FromResult(lista);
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
}
