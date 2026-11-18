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
                UsuarioIntentado = Cortar(correo??"", 150),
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
                .AsNoTracking()
                .AsQueryable();

            if (filtro.Desde is not null)
            {
                var desde = filtro.Desde.Value.Date;
                consulta = consulta.Where(x => x.FechaHora >= desde);
            }

            if (filtro.Hasta is not null)
            {
                var hasta = filtro.Hasta.Value.Date.AddDays(1);
                consulta = consulta.Where(x => x.FechaHora < hasta);
            }

            if (!string.IsNullOrWhiteSpace(filtro.Modulo))
            {
                consulta = consulta.Where(x => x.Modulo == filtro.Modulo);
            }

            if (!string.IsNullOrWhiteSpace(filtro.Resultado))
            {
                consulta = consulta.Where(x => x.Resultado == filtro.Resultado);
            }

            if (!string.IsNullOrWhiteSpace(filtro.Buscar))
            {
                var texto = filtro.Buscar.Trim();

                consulta = consulta.Where(x =>
                    (x.UsuarioIntentado ?? "").Contains(texto) ||
                    x.Accion.Contains(texto) ||
                    (x.Detalle ?? "").Contains(texto));
            }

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
