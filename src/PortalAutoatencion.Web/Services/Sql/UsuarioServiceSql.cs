using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Usuarios;
using PortalAutoatencion.Web.Services.Fake;
using System.Net.Mail;
using System.Security.Cryptography;
using static System.Net.WebRequestMethods;

namespace PortalAutoatencion.Web.Services.Sql
{
    public class UsuarioServiceSql : IUsuarioService
    {
        private readonly PortalDbContext _db;
        private readonly IPasswordHasher<Entities.UsuarioPortal> _passwordHasher;
        private readonly IEnvioCorreoService _correo;
        private readonly IHttpContextAccessor _http;
        private readonly ILogger<UsuarioServiceSql> _log;
        private static readonly string[] PerfilesValidos = [Perfiles.Administrador, Perfiles.OperadorAlmacen, Perfiles.Cliente];
        private readonly IBitacoraService _bitacoraService;

        public UsuarioServiceSql(PortalDbContext db, IPasswordHasher<Entities.UsuarioPortal> passwordHasher,
            IEnvioCorreoService correo, IHttpContextAccessor http, ILogger<UsuarioServiceSql> log, IBitacoraService bitacoraService)
        {
            _db = db;
            _passwordHasher = passwordHasher;
            _correo = correo;
            _http = http;
            _log = log;
            _bitacoraService = bitacoraService;
        }

        public async Task<ResultadoOperacion> CambiarEstadoAsync(int idUsuarioPortal, bool activo)
        {
            var usuario = await _db.UsuarioPortals.FirstOrDefaultAsync(u => u.IdUsuarioPortal == idUsuarioPortal);
            if (usuario is null)
            {
                await RegistrarBitacora("Cambiar Estado", "Usuarios", "Fallido", $"No se pudo {(activo ? "activar" : "desactivar")} al usuario con ID {idUsuarioPortal}. No existe.", idUsuarioPortal.ToString());
                return await Resultado(ResultadoOperacion.Error("El usuario ya no existe."));
            }

            usuario.IsActivo = activo;
            _db.UsuarioPortals.Update(usuario);
            await _db.SaveChangesAsync();

            // Bitácora: se activó o desactivó el usuario
            await RegistrarBitacora("Cambiar Estado", "Usuarios", "Exitoso", $"Se {(activo ? "activó" : "desactivó")} a {usuario.Nombres} {usuario.Apellidos}", usuario.IdUsuarioPortal.ToString());

            return await Resultado(ResultadoOperacion.Ok(activo
                ? $"Se activó a {usuario.Nombres} {usuario.Apellidos}."
                : $"Se desactivó a {usuario.Nombres} {usuario.Apellidos}. Ya no podrá iniciar sesión."));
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
            if (await _db.UsuarioPortals.AnyAsync(u => u.Correo == correo))
                return await Resultado(ResultadoOperacion.Error("Ya existe un usuario con ese correo."));

            // 3. Clientes: empresa obligatoria y con portal activo. Internos: sin empresa.
            // 3. Clientes: empresa obligatoria. Internos: sin empresa.
            int? idCliente = null;
            if (datos.Perfil == Perfiles.Cliente)
            {
                var cliente = await _db.Clientes.FirstOrDefaultAsync(c => c.IdCliente == datos.IdCliente);
                if (cliente is null)
                    return await Resultado(ResultadoOperacion.Error("Elige la empresa del cliente."));

                // Si la empresa no tenía el portal activo, se lo activamos automáticamente al crearle su usuario
                if (!cliente.IsPortalActivo)
                {
                    cliente.IsPortalActivo = true;
                }

                idCliente = cliente.IdCliente;
            }
            // 4. Guardar con la contraseña temporal hasheada
            var passwordTemporal = ContrasenaTemporal();
            var usuario = new Entities.UsuarioPortal
            {
                IdCliente = idCliente,
                Perfil = datos.Perfil!,
                Nombres = nombres,
                Apellidos = apellidos,
                Correo = correo,
                IsActivo = true,
                FechaRegistro = HoraLocal.Ahora(),
                RequiereCambioPassword = true      // sin Token ni TokenExpiracion
            };
            usuario.PasswordHash = _passwordHasher.HashPassword(usuario, passwordTemporal);

            try
            {
                _db.UsuarioPortals.Add(usuario);
                await _db.SaveChangesAsync();      // un solo SaveChanges: no hace falta transacción
                // Bitácora: se creó el usuario
                await RegistrarBitacora("Crear Usuario", "Usuarios", "Exitoso", $"Se creó el usuario {correo}", usuario.IdUsuarioPortal.ToString());
            }
            catch (DbUpdateException ex)
            {
                _log.LogError(ex, "No se pudo crear el usuario {Correo}", correo);
                // Bitácora: no se pudo crear el usuario
                await RegistrarBitacora("Crear Usuario", "Usuarios", "Fallido", $"No se pudo crear el usuario {correo}. Error {ex.Message}", usuario.IdUsuarioPortal.ToString());
                return await Resultado(ResultadoOperacion.Error("No se pudo crear el usuario."));
            }

            // 5. Correo DESPUÉS de guardar
            try
            {
                var req = _http.HttpContext!.Request;
                var urlLogin = $"{req.Scheme}://{req.Host}/Cuenta/Login";
                await _correo.EnviarCredencialesAsync(correo, $"{nombres} {apellidos}", passwordTemporal, urlLogin, usuario.IdUsuarioPortal);
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Usuario {correo} creado, pero falló el envío del correo", correo);
                return await Resultado(ResultadoOperacion.Error(
                    $"El usuario {correo} se creó, pero no se pudo enviar el correo con sus credenciales."));
            }

            return await Resultado(ResultadoOperacion.Ok($"Se creó el usuario {correo}. Se enviaron las credenciales a su correo."));
        }

        public async Task<ResultadoOperacion> DesbloquearAsync(int idUsuarioPortal)
        {
            var usuario = await _db.UsuarioPortals.FirstOrDefaultAsync(u => u.IdUsuarioPortal == idUsuarioPortal);
            if (usuario is null)
                return await Resultado(ResultadoOperacion.Error("El usuario ya no existe."));

            usuario.BloqueadoHasta = null;
            usuario.IntentosFallidos = 0;
            _db.UsuarioPortals.Update(usuario);
            await _db.SaveChangesAsync();

            // Bitácora: se desbloqueó la cuenta
            await RegistrarBitacora("Desbloquear Cuenta", "Usuarios", "Exitoso", $"Se desbloqueó la cuenta de {usuario.Nombres} {usuario.Apellidos}", usuario.IdUsuarioPortal.ToString());
            return await Resultado(ResultadoOperacion.Ok($"Se desbloqueó la cuenta de {usuario.Nombres} {usuario.Apellidos}."));
        }

        public async Task<int> ContarUsuariosAsync()
        {
            return await _db.UsuarioPortals.CountAsync();
        }

        public async Task<int> ContarEmpresasAsync()
        {
            return await _db.Clientes.CountAsync();
        }

        public async Task<List<EmpresaItem>> ObtenerEmpresasAsync()
        {
            return await _db.Clientes
                .AsNoTracking()
                .OrderBy(c => c.NombreCliente)
                .Select(c => new EmpresaItem(c.IdCliente, c.NombreCliente))
                .ToListAsync();
        }

        public async Task<List<UsuarioItem>> ObtenerUsuariosAsync(string? buscar, string? perfil)
        {
            var usuarios = await _db.UsuarioPortals
                .AsNoTracking()
                .Include(u => u.IdClienteNavigation)
                .ToListAsync();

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
                    Empresa = u.IdClienteNavigation?.NombreCliente,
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

        private async Task RegistrarBitacora(string accion, string modulo, string resultado, string detalle, string idAfectado)
        {
            //obtención de permanencias exitosa, registro en bitácora
            await _bitacoraService.CrearBitacoraAsync(accion, modulo, "UsuarioPortal", idAfectado, resultado, detalle);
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