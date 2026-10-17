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
    public async Task<IActionResult> Index([FromQuery] FacturasFiltro filtro)
    {
        // Todas (para el resumen) y las filtradas (para la tabla)
        var todas = await _facturas.ObtenerFacturasAsync(IdCliente);
        var filtradas = await _facturas.ObtenerFacturasAsync(IdCliente, filtro);

        return View(new FacturasViewModel
        {
            Filtro = filtro,
            Items = filtradas,
            SaldoPen = todas.Where(f => f.Moneda == "PEN").Sum(f => f.Saldo),
            SaldoUsd = todas.Where(f => f.Moneda == "USD").Sum(f => f.Saldo),
            FacturasVencidas = todas.Count(f => f.Estado == EstadoFactura.Vencida),
            FacturasPendientes = todas.Count(f => f.Estado == EstadoFactura.Pendiente),
        });
    }

    // ------------------------------------------------------------
    // GET /Facturas/Pdf/5
    // ------------------------------------------------------------
    /*public async Task<IActionResult> Pdf(int id)
    {
        // Si la factura no es de este cliente, el servicio devuelve null
        var archivo = await _facturas.ObtenerPdfAsync(IdCliente, id);
        if (archivo is null)
        {
            return NotFound();
        }

        return File(archivo.Contenido, "application/pdf", archivo.NombreArchivo);
    }*/

    public async Task<IActionResult> Pdf(int id)
    {
        var url = await _facturas.ObtenerPdfAsync(IdCliente, id);

        // No existe, no es del cliente, o Nubefact no tiene ese comprobante
        if (string.IsNullOrWhiteSpace(url))
        {
            TempData["Error"] = "El PDF de este comprobante aún no está disponible. Inténtalo más tarde.";
            return RedirectToAction(nameof(Index));
        }

        return Redirect(url);
    }
}
