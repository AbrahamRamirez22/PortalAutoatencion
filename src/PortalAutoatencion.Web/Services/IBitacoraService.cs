// ============================================================
// IBitacoraService
// Contrato de la consulta de la bitácora (solo lectura).
// - Ahora: BitacoraServiceFake (datos de prueba)
// - Después: BitacoraServiceSql (tabla Bitacora)
// Los filtros se aplican en el servicio (en SQL serán el WHERE).
// ============================================================

using PortalAutoatencion.Web.Models.Auditoria;

namespace PortalAutoatencion.Web.Services;

public interface IBitacoraService
{
    Task<List<BitacoraItem>> ObtenerAsync(FiltroBitacora filtro, int maximo);
    Task<List<string>> ObtenerModulosAsync();
}
