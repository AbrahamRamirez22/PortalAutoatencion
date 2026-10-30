using System.Security.Cryptography;

namespace PortalAutoatencion.Web.Services.Security
{
    public class TokenRecuperacionService
    {
        public string GenerarToken()
        {
            byte[] bytes = RandomNumberGenerator.GetBytes(32);

            // Convertir a Base64 URL-safe
            return Convert.ToBase64String(bytes)
                .Replace("+", "-")
                .Replace("/", "_")
                .TrimEnd('=');
        }

        public byte[] CalcularHash(string token)
        {
            byte[] bytes = Convert.FromBase64String(
                token.Replace("-", "+").Replace("_", "/")
                     + new string('=', (4 - token.Length % 4) % 4));

            return SHA256.HashData(bytes);
        }
    }
}
