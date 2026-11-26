// ============================================================
// FacturaServiceFake
// Facturas desde DatosPrueba (tabla Facturados).
// El PDF es una simulación: el backend real lo pedirá a Nubefact
// con SerieDoc + NumDoc, después de validar que sea del cliente.
// ============================================================

using System.Globalization;
using PortalAutoatencion.Web.Models.Facturas;
using static PortalAutoatencion.Web.Services.Fake.DatosPrueba;

namespace PortalAutoatencion.Web.Services.Fake;

public class FacturaServiceFake : IFacturaService
{
    public byte[] GenerarEstadoCuentaPdf(EstadoCuentaViewModel modelo)
    {
        throw new NotImplementedException();
    }

    // ------------------------------------------------------------
    // Facturas del cliente (más recientes primero)
    // ------------------------------------------------------------
    public Task<List<FacturaItem>> ObtenerFacturasAsync(int idCliente, FacturasFiltro? filtro = null)
    {
        IEnumerable<FacturaItem> facturas = Facturados
            .Where(f => f.IdCliente == idCliente)        // segregación por depositante
            .OrderByDescending(f => f.FechaEmision)
            .Select(f => new FacturaItem
            {
                IdFacturado = f.IdFacturado,
                SerieDoc = f.SerieDoc,
                NumDoc = f.NumDoc,
                FechaEmision = f.FechaEmision,
                FechaVencimiento = f.FechaVencimiento,
                Moneda = f.Moneda,
                Gravado = f.Gravado,
                MontoIgv = f.MontoIgv,
                Total = f.Total,
                Cobrado = f.Cobrado,
                Saldo = f.Saldo,
            });

        if (filtro is not null)
        {
            // Búsqueda por serie y número
            if (!string.IsNullOrWhiteSpace(filtro.Buscar))
            {
                var texto = filtro.Buscar.Trim();
                facturas = facturas.Where(f => f.NumeroComprobante.Contains(texto, StringComparison.OrdinalIgnoreCase));
            }

            // Fechas de emisión, estado y moneda
            if (filtro.Desde is not null) facturas = facturas.Where(f => f.FechaEmision.Date >= filtro.Desde.Value.Date);
            if (filtro.Hasta is not null) facturas = facturas.Where(f => f.FechaEmision.Date <= filtro.Hasta.Value.Date);
            if (!string.IsNullOrEmpty(filtro.Estado)) facturas = facturas.Where(f => f.Estado == filtro.Estado);
            if (!string.IsNullOrEmpty(filtro.Moneda)) facturas = facturas.Where(f => f.Moneda == filtro.Moneda);
        }

        return Task.FromResult(facturas.ToList());
    }

    // ------------------------------------------------------------
    // PDF: primero se valida que la factura sea del cliente
    // ------------------------------------------------------------
    public async Task<ArchivoPdf?> ObtenerPdfAsync(int idCliente, int idFacturado)
    {
        var factura = (await ObtenerFacturasAsync(idCliente)).FirstOrDefault(f => f.IdFacturado == idFacturado);
        if (factura is null)
        {
            return null;
        }

        var cliente = Clientes.First(c => c.IdCliente == idCliente);
        var f = CultureInfo.GetCultureInfo("es-PE");

        var pdf = new PdfSimple()
            .Texto(50, 790, "FACTURA ELECTRÓNICA", 16, negrita: true)
            .Texto(50, 770, factura.NumeroComprobante, 12, negrita: true)
            .Texto(330, 790, "Operador logístico · Callao", 10)
            .Texto(330, 775, "Documento de prueba (simula Nubefact)", 8)
            .Linea(50, 545, 755)
            .Texto(50, 730, "Cliente:", 10, negrita: true).Texto(150, 730, cliente.NombreCliente)
            .Texto(50, 714, "RUC:", 10, negrita: true).Texto(150, 714, cliente.RUC)
            .Texto(50, 698, "Emisión:", 10, negrita: true).Texto(150, 698, factura.FechaEmision.ToString("dd/MM/yyyy"))
            .Texto(50, 682, "Vencimiento:", 10, negrita: true).Texto(150, 682, factura.FechaVencimiento.ToString("dd/MM/yyyy"))
            .Texto(50, 666, "Moneda:", 10, negrita: true).Texto(150, 666, factura.Moneda == "USD" ? "Dólares (USD)" : "Soles (PEN)")
            .Linea(50, 545, 645)
            .Texto(330, 620, "Op. gravada:").Texto(450, 620, factura.ConMoneda(factura.Gravado))
            .Texto(330, 604, "IGV (18 %):").Texto(450, 604, factura.ConMoneda(factura.MontoIgv))
            .Texto(330, 584, "Total:", 11, negrita: true).Texto(450, 584, factura.ConMoneda(factura.Total), 11, negrita: true)
            .Linea(330, 545, 570)
            .Texto(330, 552, "Cobrado:").Texto(450, 552, factura.ConMoneda(factura.Cobrado))
            .Texto(330, 536, "Saldo:").Texto(450, 536, factura.ConMoneda(factura.Saldo))
            .Texto(50, 80, $"Generado el {DateTime.Now.ToString("dd/MM/yyyy HH:mm", f)} desde el Portal de Autoatención.", 8);

        return new ArchivoPdf($"{factura.NumeroComprobante}.pdf", pdf.Generar());
    }

    Task<string?> IFacturaService.ObtenerPdfAsync(int idCliente, int idFacturado)
    {
        throw new NotImplementedException();
    }
}
