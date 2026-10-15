// ============================================================
// DespachosController
// Consulta de despachos del cliente (EDT 3.3).
// Rutas: /Despachos            → lista con filtros
//        /Despachos/Detalle/5  → productos, guías y constancia de entrega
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
    public async Task<IActionResult> Index([FromQuery] DespachosFiltro filtro)
    {
        // El servicio aplica los filtros (en SQL será el WHERE de la consulta)
        var despachos = await _despachos.ObtenerDespachosAsync(IdCliente, filtro);
        return View(new DespachosViewModel { Filtro = filtro, Items = despachos });
    }

    // ------------------------------------------------------------
    // GET /Despachos/Detalle/5
    // ------------------------------------------------------------
    public async Task<IActionResult> Detalle(int id)
    {
        // Si el despacho no es de este cliente, el servicio devuelve null
        var detalle = await _despachos.ObtenerDetalleAsync(IdCliente, id);
        if (detalle is null)
        {
            return NotFound();
        }

        return View(detalle);
    }
}
