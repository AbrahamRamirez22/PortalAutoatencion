// ============================================================
// IngresosController
// Consulta de ingresos del cliente (EDT 3.2).
// Rutas: /Ingresos            → lista con filtros
//        /Ingresos/Detalle/5  → productos de una orden
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Ingresos;
using PortalAutoatencion.Web.Services;

namespace PortalAutoatencion.Web.Controllers;

[Authorize(Roles = Perfiles.Cliente)] // solo clientes
public class IngresosController : Controller
{
    private readonly IIngresoService _ingresos;

    public IngresosController(IIngresoService ingresos)
    {
        _ingresos = ingresos;
    }

    // Cliente de la sesión (nunca de la URL)
    private int IdCliente => int.Parse(User.FindFirstValue("IdCliente")!);

    // ------------------------------------------------------------
    // GET /Ingresos?buscar=...&desde=...&hasta=...&tipo=...
    // ------------------------------------------------------------
    public async Task<IActionResult> Index([FromQuery] IngresosFiltro filtro)
    {
        // El servicio aplica los filtros (en SQL será el WHERE de la consulta)
        var ordenes = await _ingresos.ObtenerOrdenesAsync(IdCliente, filtro);
        return View(new IngresosViewModel { Filtro = filtro, Items = ordenes });
    }

    // ------------------------------------------------------------
    // GET /Ingresos/Detalle/5
    // ------------------------------------------------------------
    public async Task<IActionResult> Detalle(int id)
    {
        // Si la orden no es de este cliente, el servicio devuelve null
        var detalle = await _ingresos.ObtenerDetalleAsync(IdCliente, id);
        if (detalle is null)
        {
            return NotFound();
        }

        return View(detalle);
    }
}
