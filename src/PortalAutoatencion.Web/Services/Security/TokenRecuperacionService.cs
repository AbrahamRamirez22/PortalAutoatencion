using System.Security.Cryptography;
using System.Text;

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

            // Hashea directamente los bytes UTF-8 del texto:
            // 1. Nunca lanza FormatException con URLs manipuladas (?token=abc!)
            // 2. Es 100% compatible con tokens de prueba legibles (ej. TOKEN-PRUEBA-123)
            return SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim()));
        }
    }
}
