using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models;

namespace PortalAutoatencion.Web.Services.Sql;

/// <summary>
/// Recuperación y restablecimiento de contraseña contra SQL Server (UsuarioPortal).
/// Reglas:
/// - Token de 256 bits (32 bytes) seguro para URL; en BD solo se guarda su hash SHA-256 (32 bytes).
/// - Vigencia de 15 minutos en UTC y de un solo uso.
/// - Solicitar un nuevo token sobrescribe automáticamente el anterior en UsuarioPortal.
/// - Al restablecer la clave se desbloquea la cuenta (IntentosFallidos = 0, BloqueadoHasta = null).
/// </summary>
public class RecuperacionServiceSql : IRecuperacionService
{
    public const int MinutosVigencia = 15;

    private readonly PortalDbContext _context;
    private readonly IPasswordHasher<UsuarioPortal> _passwordHasher;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<RecuperacionServiceSql> _logger;

    public RecuperacionServiceSql(
        PortalDbContext context,
        IPasswordHasher<UsuarioPortal> passwordHasher,
        IHttpContextAccessor httpContextAccessor,
        ILogger<RecuperacionServiceSql> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    // ------------------------------------------------------------
    // 1. Generar token de recuperación (15 min en UTC)
    // ------------------------------------------------------------
    public async Task<string?> GenerarTokenAsync(string correo)
    {
        if (string.IsNullOrWhiteSpace(correo))
        {
            return null;
        }

        var correoNormalizado = correo.Trim();

        var usuario = await _context.Set<UsuarioPortal>()
            .Include(u => u.IdClienteNavigation)
            .FirstOrDefaultAsync(u => u.Correo == correoNormalizado);

        // Si el correo no existe o el usuario/empresa está inactivo, no se emite enlace
        if (usuario is null || !usuario.IsActivo ||
            (usuario.IdClienteNavigation is not null && !usuario.IdClienteNavigation.IsPortalActivo))
        {
            await RegistrarBitacoraAsync(
                usuario?.IdUsuarioPortal,
                correoNormalizado,
                "Solicitar recuperación",
                "Fallido",
                "Solicitud de recuperación para correo no registrado o cuenta inactiva");
            return null;
        }

        // Generar token aleatorio de 32 bytes seguro para URL
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

        // Al sobrescribir TokenRecuperacionHash, cualquier enlace anterior queda anulado automáticamente
        usuario.TokenRecuperacionHash = CalcularHash(token);
        usuario.TokenExpiracion = DateTime.UtcNow.AddMinutes(MinutosVigencia);

        await _context.SaveChangesAsync();

        await RegistrarBitacoraAsync(
            usuario.IdUsuarioPortal,
            usuario.Correo,
            "Solicitar recuperación",
            "Exitoso",
            $"Token de recuperación generado con vigencia de {MinutosVigencia} minutos");

        return token;
    }

    // ------------------------------------------------------------
    // 2. Verificar estado del token enviado en la URL
    // ------------------------------------------------------------
    public async Task<EstadoToken> VerificarAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return EstadoToken.Invalido;
        }

        var hash = CalcularHash(token);

        var usuario = await _context.Set<UsuarioPortal>()
            .AsNoTracking()
            .Include(u => u.IdClienteNavigation)
            .FirstOrDefaultAsync(u => u.TokenRecuperacionHash == hash);

        if (usuario is null || !usuario.IsActivo ||
            (usuario.IdClienteNavigation is not null && !usuario.IdClienteNavigation.IsPortalActivo))
        {
            return EstadoToken.Invalido;
        }

        if (!usuario.TokenExpiracion.HasValue || DateTime.UtcNow > usuario.TokenExpiracion.Value)
        {
            return EstadoToken.Vencido;
        }

        return EstadoToken.Valido;
    }

    // ------------------------------------------------------------
    // 3. Restablecer la contraseña, invalidar token y desbloquear
    // ------------------------------------------------------------
    public async Task<bool> RestablecerAsync(string token, string nuevaPassword)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(nuevaPassword))
        {
            return false;
        }

        var hash = CalcularHash(token);
        var ahora = HoraLocal.Ahora();

        var usuario = await _context.Set<UsuarioPortal>()
            .Include(u => u.IdClienteNavigation)
            .FirstOrDefaultAsync(u => u.TokenRecuperacionHash == hash);

        if (usuario is null || !usuario.IsActivo ||
            (usuario.IdClienteNavigation is not null && !usuario.IdClienteNavigation.IsPortalActivo))
        {
            return false;
        }

        if (!usuario.TokenExpiracion.HasValue || ahora > usuario.TokenExpiracion.Value)
        {
            await RegistrarBitacoraAsync(
                usuario.IdUsuarioPortal,
                usuario.Correo,
                "Restablecer contraseña",
                "Fallido",
                "Intento de restablecimiento con token vencido");
            return false;
        }

        // Actualizar hash de contraseña con PasswordHasher oficial
        usuario.PasswordHash = _passwordHasher.HashPassword(usuario, nuevaPassword);

        // Invalidar token (un solo uso)
        usuario.TokenRecuperacionHash = null;
        usuario.TokenExpiracion = null;

        // Desbloquear la cuenta y limpiar bandera de cambio obligatorio
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        usuario.RequiereCambioPassword = false;

        await _context.SaveChangesAsync();

        await RegistrarBitacoraAsync(
            usuario.IdUsuarioPortal,
            usuario.Correo,
            "Restablecer contraseña",
            "Exitoso",
            "Contraseña restablecida exitosamente y cuenta desbloqueada");

        return true;
    }

    private static byte[] CalcularHash(string token) =>
        SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim()));

    private async Task RegistrarBitacoraAsync(int? idUsuario, string usuarioIntentado, string accion, string resultado, string detalle)
    {
        var bitacora = new Bitacora
        {
            IdUsuarioPortal = idUsuario,
            UsuarioIntentado = Cortar(usuarioIntentado, 150),
            Accion = accion,
            Modulo = "Autenticación",
            EntidadAfectada = "UsuarioPortal",
            RegistroAfectadoId = idUsuario?.ToString(),
            Resultado = resultado, // CHECK: 'Exitoso' o 'Fallido'
            DireccionIP = Cortar(ObtenerIp(), 45),
            UserAgent = Cortar(_httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString() ?? "Portal Web", 300),
            Detalle = Cortar(detalle, 1000),
            FechaHora = HoraLocal.Ahora()
        };

        try
        {
            _context.Set<Bitacora>().Add(bitacora);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _context.Entry(bitacora).State = EntityState.Detached;
            _logger.LogError(ex, "No se pudo registrar la bitácora de recuperación de contraseña");
        }
    }

    private string ObtenerIp()
    {
        var ip = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
        return ip == "::1" ? "127.0.0.1" : ip;
    }

    private static string Cortar(string texto, int max) => texto.Length > max ? texto[..max] : texto;
}