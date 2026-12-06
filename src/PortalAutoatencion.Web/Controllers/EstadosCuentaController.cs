// ============================================================
// EstadosCuentaController
// Estado de cuenta del cliente (EDT 3.6).
// Ruta: /EstadosCuenta?moneda=PEN&desde=...&hasta=...
// La descarga en PDF usa la impresión del navegador
// ("Guardar como PDF"), con estilos propios para imprimir.
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Facturas;
using PortalAutoatencion.Web.Services;

namespace PortalAutoatencion.Web.Controllers;

[Authorize(Roles = Perfiles.Cliente)] // solo clientes
public class EstadosCuentaController : Controller
{
    private readonly IFacturaService _facturas;

    public EstadosCuentaController(IFacturaService facturas)
    {
        _facturas = facturas;
    }

    // ------------------------------------------------------------
    // GET /EstadosCuenta
    // ------------------------------------------------------------

    public async Task<IActionResult> Index(string? moneda, DateTime? desde, DateTime? hasta)
    {
        var modelo = await ConstruirModeloAsync(moneda, desde, hasta);
        return View(modelo);
    }

    //descargar pdf
    [HttpGet]
    public async Task<IActionResult> DescargarPdf(string? moneda, DateTime? desde, DateTime? hasta)
    {
        var modelo = await ConstruirModeloAsync(moneda, desde, hasta);
        var pdf = _facturas.GenerarEstadoCuentaPdf(modelo);

        var nombre = $"EstadoCuenta_{modelo.Moneda}_{DateTime.Now:yyyyMMdd}.pdf";
        return File(pdf, "application/pdf");
    }

    private async Task<EstadoCuentaViewModel> ConstruirModeloAsync(string? moneda, DateTime? desde, DateTime? hasta)
    {
        // 1. Facturas del cliente de la sesión (nunca de la URL)
        var idCliente = int.Parse(User.FindFirstValue("IdCliente")!);
        var todas = await _facturas.ObtenerFacturasAsync(idCliente);

        // 2. Moneda: la pedida, o la primera que tenga movimientos
        var monedas = todas.Select(f => f.Moneda).Distinct().OrderBy(m => m == "USD").ToList();
        var monedaElegida = moneda is "PEN" or "USD" ? moneda : monedas.FirstOrDefault() ?? "PEN";

        // 3. Filtros: moneda y periodo de emisión
        var facturas = todas.Where(f => f.Moneda == monedaElegida);
        if (desde is not null) facturas = facturas.Where(f => f.FechaEmision.Date >= desde.Value.Date);
        if (hasta is not null) facturas = facturas.Where(f => f.FechaEmision.Date <= hasta.Value.Date);
        var lista = facturas.OrderByDescending(f => f.IdFacturado).ToList();

        // 4. Saldo pendiente según su antigüedad
        var conSaldo = lista.Where(f => f.Saldo > 0).ToList();
        decimal Tramo(int minDias, int maxDias) => conSaldo
            .Where(f => EstadoCuentaViewModel.DiasVencida(f) >= minDias && EstadoCuentaViewModel.DiasVencida(f) <= maxDias)
            .Sum(f => f.Saldo);

        return new EstadoCuentaViewModel
        {
            Moneda = monedaElegida,
            Desde = desde,
            Hasta = hasta,
            MonedasConMovimiento = monedas,
            NombreCliente = User.FindFirstValue("NombreCliente") ?? "",
            TotalFacturado = lista.Sum(f => f.Total),
            TotalCobrado = lista.Sum(f => f.Cobrado),
            SaldoVencido = conSaldo.Where(f => f.Estado == EstadoFactura.Vencida).Sum(f => f.Saldo),
            PorVencer = conSaldo.Where(f => EstadoCuentaViewModel.DiasVencida(f) == 0).Sum(f => f.Saldo),
            Vencido1a30 = Tramo(1, 30),
            Vencido31a60 = Tramo(31, 60),
            VencidoMas60 = Tramo(61, int.MaxValue),
            Comprobantes = lista,
        };
    }

    /*public async Task<IActionResult> Index(string? moneda, DateTime? desde, DateTime? hasta)
    {
        // 1. Facturas del cliente de la sesión (nunca de la URL)
        var idCliente = int.Parse(User.FindFirstValue("IdCliente")!);
        var todas = await _facturas.ObtenerFacturasAsync(idCliente);

        // 2. Moneda: la pedida, o la primera que tenga movimientos
        var monedas = todas.Select(f => f.Moneda).Distinct().OrderBy(m => m == "USD").ToList();
        var monedaElegida = moneda is "PEN" or "USD"  ? moneda : monedas.FirstOrDefault() ?? "PEN";

        // 3. Filtros: moneda y periodo de emisión
        var facturas = todas.Where(f => f.Moneda == monedaElegida);
        if (desde is not null) facturas = facturas.Where(f => f.FechaEmision.Date >= desde.Value.Date);
        if (hasta is not null) facturas = facturas.Where(f => f.FechaEmision.Date <= hasta.Value.Date);
        var lista = facturas.OrderByDescending(f => f.IdFacturado).ToList();

        // 4. Saldo pendiente según su antigüedad
        var conSaldo = lista.Where(f => f.Saldo > 0).ToList();
        decimal Tramo(int minDias, int maxDias) => conSaldo
            .Where(f => EstadoCuentaViewModel.DiasVencida(f) >= minDias && EstadoCuentaViewModel.DiasVencida(f) <= maxDias)
            .Sum(f => f.Saldo);

        var modelo = new EstadoCuentaViewModel
        {
            Moneda = monedaElegida,
            Desde = desde,
            Hasta = hasta,
            MonedasConMovimiento = monedas,
            NombreCliente = User.FindFirstValue("NombreCliente") ?? "",
            TotalFacturado = lista.Sum(f => f.Total),
            TotalCobrado = lista.Sum(f => f.Cobrado),
            SaldoVencido = conSaldo.Where(f => f.Estado == EstadoFactura.Vencida).Sum(f => f.Saldo),
            PorVencer = conSaldo.Where(f => EstadoCuentaViewModel.DiasVencida(f) == 0).Sum(f => f.Saldo),
            Vencido1a30 = Tramo(1, 30),
            Vencido31a60 = Tramo(31, 60),
            VencidoMas60 = Tramo(61, int.MaxValue),
            Comprobantes = lista,
        };

        return View(modelo);
    }*/
}
