// ============================================================
// RecuperacionServiceFake
// Tokens de recuperación en memoria. Sigue las mismas reglas
// que el backend (UsuarioPortal.TokenRecuperacionHash y
// TokenExpiracion): hash SHA-256, 15 minutos, un solo uso,
// un token vigente por usuario.
// ============================================================

using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using PortalAutoatencion.Web.Models;

namespace PortalAutoatencion.Web.Services.Fake;

public class RecuperacionServiceFake : IRecuperacionService
{
    private static readonly TimeSpan Vigencia = TimeSpan.FromMinutes(15);

    // Solicitudes guardadas por hash del token (el token real solo viaja en el enlace)
    private static readonly Dictionary<string, Solicitud> _solicitudes = [];

    private class Solicitud
    {
        public string Correo { get; init; } = "";
        public DateTime Expira { get; init; }
        public bool Usado { get; set; }
    }

    // --- 1. Crear el token ---
    public Task<string?> GenerarTokenAsync(string correo) => Task.FromResult(GenerarToken(correo));

    private static string? GenerarToken(string correo)
    {
        correo = correo.Trim();
        var usuario = AutenticacionServiceFake.Buscar(correo);
        if (usuario is null || !usuario.IsActivo)   // usuario dado de baja: no recibe enlace
        {
            return null;
        }

        // 32 bytes aleatorios, en formato seguro para una URL
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

        lock (_solicitudes)
        {
            // Pedir un enlace nuevo anula los anteriores del mismo correo
            foreach (var anterior in _solicitudes.Values.Where(s => s.Correo.Equals(correo, StringComparison.OrdinalIgnoreCase)))
            {
                anterior.Usado = true;
            }

            _solicitudes[Hash(token)] = new Solicitud { Correo = correo, Expira = DateTime.Now.Add(Vigencia) };
        }

        return token;
    }

    // --- 2. Revisar el enlace ---
    public Task<EstadoToken> VerificarAsync(string? token) => Task.FromResult(Verificar(token));

    private static EstadoToken Verificar(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return EstadoToken.Invalido;
        }

        lock (_solicitudes)
        {
            if (!_solicitudes.TryGetValue(Hash(token), out var solicitud)) return EstadoToken.Invalido;
            if (solicitud.Usado) return EstadoToken.Usado;
            if (DateTime.Now > solicitud.Expira) return EstadoToken.Vencido;
            return EstadoToken.Valido;
        }
    }

    // --- 3. Cambiar la contraseña ---
    public Task<bool> RestablecerAsync(string token, string nuevaPassword) => Task.FromResult(Restablecer(token, nuevaPassword));

    private static bool Restablecer(string token, string nuevaPassword)
    {
        lock (_solicitudes)
        {
            if (Verificar(token) != EstadoToken.Valido)
            {
                return false;
            }

            var solicitud = _solicitudes[Hash(token)];
            AutenticacionServiceFake.CambiarPassword(solicitud.Correo, nuevaPassword);
            solicitud.Usado = true; // un solo uso
            return true;
        }
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
