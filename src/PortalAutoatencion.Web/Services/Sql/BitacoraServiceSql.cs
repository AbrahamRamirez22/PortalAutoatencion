using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Auditoria;
using PortalAutoatencion.Web.Services.Reporte;
using System.Diagnostics;
using System.Security.Claims;

namespace PortalAutoatencion.Web.Services.Sql
{
    public class BitacoraServiceSql : IBitacoraService
    {
        private readonly PortalDbContext _db;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<AutenticacionServiceSql> _logger;

        public BitacoraServiceSql(PortalDbContext db, ILogger<AutenticacionServiceSql> logger, IHttpContextAccessor httpContextAccessor)
        {
            _db = db;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<bool> CrearBitacoraAsync(
                string accion, string modulo, string entidadAfectada,
                string registroAfectadoId, string resultado, string detalle,
                int? idUsuarioManual = null, string? usuarioManual = null)
        {
            var user = _httpContextAccessor.HttpContext?.User;
            int? idUsuario = idUsuarioManual;
            string? correo = usuarioManual;

            if (idUsuario is null && user?.Identity?.IsAuthenticated == true)
            {
                if (int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) idUsuario = id;
                correo ??= user.FindFirstValue(ClaimTypes.Email);
            }
            var bitacora = new Bitacora
            {
                IdUsuarioPortal = idUsuario,
                UsuarioIntentado = Cortar(correo ?? "", 150),
                Accion = accion,
                Modulo = modulo,
                EntidadAfectada = entidadAfectada,
                RegistroAfectadoId = registroAfectadoId,
                Resultado = resultado, // CHECK: 'Exitoso' o 'Fallido'
                DireccionIP = Cortar(ObtenerIp(), 45),
                UserAgent = Cortar(_httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString() ?? "Portal Web", 300),
                Detalle = Cortar(detalle, 1000),
                FechaHora = HoraLocal.Ahora()
            };

            try
            {
                _db.Bitacoras.Add(bitacora);
                await _db.SaveChangesAsync();
                return true;
            } catch (Exception ex)
            {
                _db.Entry(bitacora).State = EntityState.Detached; // no dejar la fila fallida pendiente
                _logger.LogError(ex, "No se pudo registrar la bitácora de autenticación");
                return false;
            }
        }

        public async Task<List<BitacoraItem>> ObtenerAsync(FiltroBitacora filtro, int maximo)
        {
            var consulta = _db.Bitacoras
                .Where(x => 
                    (filtro.Desde == null ? true : x.FechaHora >= filtro.Desde.Value.Date)&&
                    (filtro.Hasta == null ? true : x.FechaHora < filtro.Hasta.Value.Date.AddDays(1)) &&
                    (string.IsNullOrWhiteSpace(filtro.Modulo) ? true : x.Modulo == filtro.Modulo) &&
                    (string.IsNullOrWhiteSpace(filtro.Resultado) ? true : x.Resultado == filtro.Resultado) &&
                    (string.IsNullOrWhiteSpace(filtro.Buscar) ? true : (x.UsuarioIntentado ?? "").Contains(filtro.Buscar) || x.Accion.Contains(filtro.Buscar) || (x.Detalle ?? "").Contains(filtro.Buscar))
                    )
                .AsNoTracking()
                .AsQueryable();

            return await consulta
                .OrderByDescending(x => x.FechaHora)
                .Take(maximo)
                .Select(x => new BitacoraItem
                {
                    IdBitacora = x.IdBitacora,
                    FechaHora = x.FechaHora,
                    Usuario = x.UsuarioIntentado ?? "",
                    Modulo = x.Modulo,
                    Accion = x.Accion,
                    Resultado = x.Resultado,
                    DireccionIp = x.DireccionIP,
                    Detalle = x.Detalle
                })
                .ToListAsync();
        }
        public async Task<List<string>> ObtenerModulosAsync()
        {
            return await _db.Bitacoras.Select(x => x.Modulo).Distinct().OrderBy(x => x).ToListAsync();
        }

        private static string Cortar(string texto, int max) => texto.Length > max ? texto[..max] : texto;
        private string ObtenerIp()
        {
            var ip = _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
            return ip == "::1" ? "127.0.0.1" : ip;
        }
    }
}
