// ============================================================
// IBitacoraService
// Contrato de la consulta de la bitácora (solo lectura).
// - Ahora: BitacoraServiceFake (datos de prueba)
// - Después: BitacoraServiceSql (tabla Bitacora)
// Los filtros se aplican en el servicio (en SQL serán el WHERE).
// ============================================================

using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models.Auditoria;

namespace PortalAutoatencion.Web.Services;

public interface IBitacoraService
{
    Task<List<BitacoraItem>> ObtenerAsync(FiltroBitacora filtro, int maximo);
    Task<List<string>> ObtenerModulosAsync();
    Task<bool> CrearBitacoraAsync(string accion, string modulo, string entidadAfectada,
                string registroAfectadoId, string resultado, string detalle,
                int? idUsuarioManual = null, string? usuarioManual = null);
}
