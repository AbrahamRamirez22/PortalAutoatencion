using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Services.Reporte;

namespace PortalAutoatencion.Web.Services.Sql;

/// <summary>
/// Autenticación contra SQL Server (tabla UsuarioPortal).
/// Reglas: bloqueo temporal tras MaxIntentos fallidos, usuario o cliente deshabilitado, y auditoría en Bitacora.
/// Las marcas de tiempo de bloqueo y último acceso se guardan en hora de Lima (HoraLocal.Ahora()).
/// </summary>
public class AutenticacionServiceSql : IAutenticacionService
{
    public const int MaxIntentos = 5;
    public const int MinutosBloqueo = 15;

    // Hash de relleno: si el correo no existe, se verifica contra este hash para que la respuesta tarde
    // lo mismo que con un correo real y no se pueda descubrir qué correos están registrados midiendo el tiempo.
    private static readonly string HashRelleno =
        new PasswordHasher<UsuarioPortal>().HashPassword(new UsuarioPortal(), Guid.NewGuid().ToString("N"));

    //private static readonly TimeZoneInfo ZonaLima = ObtenerZonaLima();

    private readonly PortalDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IPasswordHasher<UsuarioPortal> _passwordHasher;
    private readonly ILogger<AutenticacionServiceSql> _logger;
    //
    private readonly IBitacoraService _bitacoraService;

    public AutenticacionServiceSql(
        PortalDbContext context,
        IHttpContextAccessor httpContextAccessor,
        IPasswordHasher<UsuarioPortal> passwordHasher,
        ILogger<AutenticacionServiceSql> logger,
        IBitacoraService bitacoraService)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _passwordHasher = passwordHasher;
        _logger = logger;
        _bitacoraService = bitacoraService;
    }

    public async Task<ResultadoLogin> ValidarAsync(string correo, string password)
    {
        if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrEmpty(password))
        {
            return new ResultadoLogin { Estado = EstadoLogin.Incorrecto };
        }

        var correoNormalizado = correo.Trim();
        var ahora = HoraLocal.Ahora();

        // 1. Buscar al usuario junto con su empresa cliente
        var usuario = await _context.Set<UsuarioPortal>()
            .Include(u => u.IdClienteNavigation)
            .FirstOrDefaultAsync(u => u.Correo == correoNormalizado);

        if (usuario is null)
        {
            _passwordHasher.VerifyHashedPassword(null!, HashRelleno, password); // igualar el tiempo de respuesta
            await RegistrarBitacoraAsync(null, correoNormalizado, "Fallido", "Intento con correo no registrado");
            return new ResultadoLogin { Estado = EstadoLogin.Incorrecto };
        }

        // 2. Cuenta bloqueada temporalmente
        if (usuario.BloqueadoHasta.HasValue && usuario.BloqueadoHasta.Value > ahora)
        {
            await RegistrarBitacoraAsync(usuario.IdUsuarioPortal, correoNormalizado, "Fallido",
                "Intento de acceso en cuenta bloqueada temporalmente");
            return new ResultadoLogin
            {
                Estado = EstadoLogin.Bloqueado,
                BloqueadoHasta = usuario.BloqueadoHasta.Value
            };
        }

        // 3. Contraseña (solo verificación criptográfica; no hay contraseñas en texto plano ni atajos)
        var verificacion = VerificarPassword(usuario, password);
        if (verificacion == PasswordVerificationResult.Failed)
        {
            usuario.IntentosFallidos++;
            var bloquear = usuario.IntentosFallidos >= MaxIntentos;
            if (bloquear)
            {
                usuario.IntentosFallidos = 0;
                usuario.BloqueadoHasta = ahora.AddMinutes(MinutosBloqueo);
            }
            await _context.SaveChangesAsync();

            await RegistrarBitacoraAsync(usuario.IdUsuarioPortal, correoNormalizado, "Fallido",
                bloquear
                    ? $"Cuenta bloqueada por {MinutosBloqueo} minutos tras {MaxIntentos} intentos fallidos"
                    : "Contraseña incorrecta");

            return bloquear
                ? new ResultadoLogin { Estado = EstadoLogin.Bloqueado, BloqueadoHasta = usuario.BloqueadoHasta!.Value }
                : new ResultadoLogin { Estado = EstadoLogin.Incorrecto };
        }

        // 4. Usuario inactivo o empresa deshabilitada en el portal (se revisa después de la contraseña
        //    para no revelar el estado de una cuenta a quien no conoce la clave)
        var cliente = usuario.IdClienteNavigation;
        if (!usuario.IsActivo || (cliente is not null && !cliente.IsPortalActivo))
        {
            await RegistrarBitacoraAsync(usuario.IdUsuarioPortal, correoNormalizado, "Fallido",
                "Usuario o cliente inactivo en el portal");
            return new ResultadoLogin { Estado = EstadoLogin.Deshabilitado };
        }

        // 5. Acceso correcto: reiniciar contadores y registrar el último acceso
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        usuario.UltimoAcceso = ahora;
        if (verificacion == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.PasswordHash = _passwordHasher.HashPassword(usuario, password); // actualizar a parámetros vigentes
        }
        await _context.SaveChangesAsync();

        await RegistrarBitacoraAsync(usuario.IdUsuarioPortal, correoNormalizado, "Exitoso", "Inicio de sesión correcto");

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
                RequiereCambioPassword = usuario.RequiereCambioPassword
            }
        };
    }

    /// <summary>
    /// Guarda la contraseña que crea el usuario después de entrar con una temporal y apaga RequiereCambioPassword.
    /// </summary>
    public async Task<bool> CambiarPasswordAsync(int idUsuarioPortal, string nuevaPassword)
    {
        var usuario = await _context.Set<UsuarioPortal>()
            .FirstOrDefaultAsync(u => u.IdUsuarioPortal == idUsuarioPortal);

        if (usuario is null || !usuario.IsActivo || string.IsNullOrEmpty(nuevaPassword))
        {
            return false;
        }

        usuario.PasswordHash = _passwordHasher.HashPassword(usuario, nuevaPassword);
        usuario.RequiereCambioPassword = false;
        await _context.SaveChangesAsync();

        await RegistrarBitacoraAsync(usuario.IdUsuarioPortal, usuario.Correo, "Exitoso",
            "Cambió la contraseña temporal por una propia", "Cambiar contraseña");
        return true;
    }

    private PasswordVerificationResult VerificarPassword(UsuarioPortal usuario, string password)
    {
        if (string.IsNullOrEmpty(usuario.PasswordHash)) return PasswordVerificationResult.Failed;

        // Si la BD aún tiene el texto del script de prueba ("AQAAAA...HashSimulado..."),
        // valida la clave de prueba (ej. "123456") y devuelve SuccessRehashNeeded para que el Paso 5
        // grabe automáticamente un hash criptográfico real en SQL Server.
        //if (usuario.PasswordHash.Contains("HashSimulado", StringComparison.Ordinal))
        //{
        //    //se usa 123456 como contraseña temporal para todos los usuarios de prueba, y se fuerza a cambiarla
        //    return password == "123456" 
        //        ? PasswordVerificationResult.SuccessRehashNeeded
        //        : PasswordVerificationResult.Failed;
        //}

        try
        {
            return _passwordHasher.VerifyHashedPassword(usuario, usuario.PasswordHash, password);
        }
        catch (FormatException ex)
        {
            _logger.LogWarning(ex, "El usuario {Id} tiene un PasswordHash con formato inválido", usuario.IdUsuarioPortal);
            return PasswordVerificationResult.Failed;
        }
    }

    /// <summary>
    /// Registra el intento en Bitacora con su propio SaveChanges: si la auditoría falla, el inicio de sesión no se rompe.
    /// </summary>
    private async Task RegistrarBitacoraAsync(int? idUsuario, string usuarioIntentado, string resultado, string detalle,
        string accion = "Iniciar sesión")
    {
        await _bitacoraService.CrearBitacoraAsync(accion,"Autenticación", "UsuarioPortal", idUsuario?.ToString() ?? "", resultado, detalle,idUsuario, usuarioIntentado);
    }
    //private static DateTime ALima(DateTime utc) =>
    //    TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), ZonaLima);

    //private static TimeZoneInfo ObtenerZonaLima()
    //{
    //    foreach (var id in new[] { "America/Lima", "SA Pacific Standard Time" }) // Linux / Windows
    //    {
    //        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
    //        catch (TimeZoneNotFoundException) { }
    //        catch (InvalidTimeZoneException) { }
    //    }
    //    return TimeZoneInfo.Utc;
    //}
}
