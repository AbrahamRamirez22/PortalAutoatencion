// ============================================================
// IFacturaService
// Contrato de la consulta de facturas.
// - Ahora: FacturaServiceFake (datos de prueba + PDF simulado)
// - Después: FacturacionServiceSql + cliente de Nubefact
// Asíncrono (Task): el servidor no se queda bloqueado esperando
// a la base de datos y puede atender a otros usuarios mientras tanto.
// ============================================================

using PortalAutoatencion.Web.Models.Facturas;

namespace PortalAutoatencion.Web.Services;

public interface IFacturaService
{
    // Facturas de UN cliente (segregación por depositante; el filtro lo aplica la consulta)
    Task<List<FacturaItem>> ObtenerFacturasAsync(int idCliente, FacturasFiltro? filtro = null);

    // PDF del comprobante. Devuelve null si la factura no existe
    // o si NO pertenece a ese cliente.
   /* Task<ArchivoPdf?> ObtenerPdfAsync(int idCliente, int idFacturado);*/
    Task<string?> ObtenerPdfAsync(int idCliente, int idFacturado);

    //imprimir estado de cuenta en pdf
    byte[] GenerarEstadoCuentaPdf(EstadoCuentaViewModel modelo);

}

// Archivo listo para descargar
public record ArchivoPdf(string NombreArchivo, byte[] Contenido);
