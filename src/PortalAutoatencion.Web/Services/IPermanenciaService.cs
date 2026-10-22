// ============================================================
// IPermanenciaService
// Contrato del control de permanencia aduanera (Administrador).
// - Ahora: PermanenciaServiceFake (datos de prueba)
// - Después: PermanenciaServiceSql (OrdenIngresos con saldo,
//   AlertaVencimientoAduanero y ReglaAlertaPermanencia)
// Los filtros se aplican en el servicio (en SQL serán el WHERE).
// ============================================================

using PortalAutoatencion.Web.Models.Permanencia;

namespace PortalAutoatencion.Web.Services;

public interface IPermanenciaService
{
    // Órdenes en depósito aduanero con saldo, de todos los clientes
    Task<List<PermanenciaItem>> ObtenerAsync(FiltroPermanencia? filtro = null);

    // Clientes para el filtro
    Task<List<ClienteOpcion>> ObtenerClientesAsync();
}
