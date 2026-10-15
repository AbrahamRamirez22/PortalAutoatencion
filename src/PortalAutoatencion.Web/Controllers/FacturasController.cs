// ============================================================
// FacturasController
// Consulta de facturas del cliente (EDT 3.5).
// Rutas: /Facturas         → lista con filtros y resumen
//        /Facturas/Pdf/5   → descarga del comprobante
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Facturas;
using PortalAutoatencion.Web.Services;

namespace PortalAutoatencion.Web.Controllers;

[Authorize(Roles = Perfiles.Cliente)] // solo clientes
public class FacturasController : Controller
{
    private readonly IFacturaService _facturas;

    public FacturasController(IFacturaService facturas)
    {
        _facturas = facturas;
    }

    // Cliente de la sesión (nunca de la URL)
    private int IdCliente => int.Parse(User.FindFirstValue("IdCliente")!);

    // ------------------------------------------------------------
    // GET /Facturas?buscar=...&desde=...&hasta=...&estado=...&moneda=...
    // ------------------------------------------------------------
    public IActionResult Index([FromQuery] FacturasFiltro filtro)
    {
        var todas = _facturas.ObtenerFacturas(IdCliente);
        IEnumerable<FacturaItem> resultado = todas;

        // Búsqueda por serie y número
        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            resultado = resultado.Where(f => f.NumeroComprobante.Contains(texto, StringComparison.OrdinalIgnoreCase));
        }

        // Rango de fechas de emisión
        if (filtro.Desde is not null)
        {
            resultado = resultado.Where(f => f.FechaEmision.Date >= filtro.Desde.Value.Date);
        }
        if (filtro.Hasta is not null)
        {
            resultado = resultado.Where(f => f.FechaEmision.Date <= filtro.Hasta.Value.Date);
        }

        // Estado y moneda
        if (!string.IsNullOrEmpty(filtro.Estado))
        {
            resultado = resultado.Where(f => f.Estado == filtro.Estado);
        }
        if (!string.IsNullOrEmpty(filtro.Moneda))
        {
            resultado = resultado.Where(f => f.Moneda == filtro.Moneda);
        }

        return View(new FacturasViewModel
        {
            Filtro = filtro,
            Items = resultado.ToList(),
            SaldoPen = todas.Where(f => f.Moneda == "PEN").Sum(f => f.Saldo),
            SaldoUsd = todas.Where(f => f.Moneda == "USD").Sum(f => f.Saldo),
            FacturasVencidas = todas.Count(f => f.Estado == EstadoFactura.Vencida),
            FacturasPendientes = todas.Count(f => f.Estado == EstadoFactura.Pendiente),
        });
    }

    // ------------------------------------------------------------
    // GET /Facturas/Pdf/5
    // ------------------------------------------------------------
    public IActionResult Pdf(int id)
    {
        // Si la factura no es de este cliente, el servicio devuelve null
        var archivo = _facturas.ObtenerPdf(IdCliente, id);
        if (archivo is null)
        {
            return NotFound();
        }

        return File(archivo.Contenido, "application/pdf", archivo.NombreArchivo);
    }
}
