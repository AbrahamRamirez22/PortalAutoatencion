// ============================================================
// IFacturaService
// Contrato de la consulta de facturas.
// - Ahora: FacturaServiceFake (datos de prueba + PDF simulado)
// - Después: FacturacionServiceSql + cliente de Nubefact
// ============================================================

using PortalAutoatencion.Web.Models.Facturas;

namespace PortalAutoatencion.Web.Services;

public interface IFacturaService
{
    // Facturas de UN cliente (segregación por depositante)
    List<FacturaItem> ObtenerFacturas(int idCliente);

    // PDF del comprobante. Devuelve null si la factura no existe
    // o si NO pertenece a ese cliente.
    ArchivoPdf? ObtenerPdf(int idCliente, int idFacturado);
}

// Archivo listo para descargar
public record ArchivoPdf(string NombreArchivo, byte[] Contenido);
