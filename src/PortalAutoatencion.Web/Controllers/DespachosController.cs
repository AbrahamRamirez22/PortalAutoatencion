// ============================================================
// DespachosController
// Consulta de despachos del cliente (EDT 3.3).
// Rutas: /Despachos            → lista con filtros
//        /Despachos/Detalle/5  → productos, guías y vehículo
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Despachos;
using PortalAutoatencion.Web.Services;

namespace PortalAutoatencion.Web.Controllers;

[Authorize(Roles = Perfiles.Cliente)] // solo clientes
public class DespachosController : Controller
{
    private readonly IDespachoService _despachos;

    public DespachosController(IDespachoService despachos)
    {
        _despachos = despachos;
    }

    // Cliente de la sesión (nunca de la URL)
    private int IdCliente => int.Parse(User.FindFirstValue("IdCliente")!);

    // ------------------------------------------------------------
    // GET /Despachos?buscar=...&desde=...&hasta=...&estado=...
    // ------------------------------------------------------------
    public IActionResult Index([FromQuery] DespachosFiltro filtro)
    {
        IEnumerable<AutorizacionRetiroItem> resultado = _despachos.ObtenerDespachos(IdCliente);

        // Búsqueda por autorización, documento, producto o guía
        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            resultado = resultado.Where(a =>
                a.NumeroAutorizacion.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                a.NumDocumentoRef.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                a.DetalleTexto.Contains(texto, StringComparison.OrdinalIgnoreCase));
        }

        // Rango de fechas (incluye el día "hasta" completo)
        if (filtro.Desde is not null)
        {
            resultado = resultado.Where(a => a.FechaAutorizacion.Date >= filtro.Desde.Value.Date);
        }
        if (filtro.Hasta is not null)
        {
            resultado = resultado.Where(a => a.FechaAutorizacion.Date <= filtro.Hasta.Value.Date);
        }

        // Estado
        if (!string.IsNullOrEmpty(filtro.Estado))
        {
            resultado = resultado.Where(a => a.Estado == filtro.Estado);
        }

        return View(new DespachosViewModel { Filtro = filtro, Items = resultado.ToList() });
    }

    // ------------------------------------------------------------
    // GET /Despachos/Detalle/5
    // ------------------------------------------------------------
    public IActionResult Detalle(int id)
    {
        // Si el despacho no es de este cliente, el servicio devuelve null
        var detalle = _despachos.ObtenerDetalle(IdCliente, id);
        if (detalle is null)
        {
            return NotFound();
        }

        return View(detalle);
    }
}
