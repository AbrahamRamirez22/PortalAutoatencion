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
    public IActionResult Index([FromQuery] IngresosFiltro filtro)
    {
        IEnumerable<OrdenIngresoItem> resultado = _ingresos.ObtenerOrdenes(IdCliente);

        // Búsqueda por número de orden, mercadería o producto
        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            resultado = resultado.Where(o =>
                o.NumeroOrden.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                o.DescripcionMercaderia.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                o.ProductosTexto.Contains(texto, StringComparison.OrdinalIgnoreCase));
        }

        // Rango de fechas (incluye el día "hasta" completo)
        if (filtro.Desde is not null)
        {
            resultado = resultado.Where(o => o.FechaIngreso.Date >= filtro.Desde.Value.Date);
        }
        if (filtro.Hasta is not null)
        {
            resultado = resultado.Where(o => o.FechaIngreso.Date <= filtro.Hasta.Value.Date);
        }

        // Tipo de ingreso
        if (filtro.Tipo == "Aduanero")
        {
            resultado = resultado.Where(o => o.EsAduanero);
        }
        else if (filtro.Tipo == "Nacionalizado")
        {
            resultado = resultado.Where(o => !o.EsAduanero);
        }

        return View(new IngresosViewModel { Filtro = filtro, Items = resultado.ToList() });
    }

    // ------------------------------------------------------------
    // GET /Ingresos/Detalle/5
    // ------------------------------------------------------------
    public IActionResult Detalle(int id)
    {
        // Si la orden no es de este cliente, el servicio devuelve null
        var detalle = _ingresos.ObtenerDetalle(IdCliente, id);
        if (detalle is null)
        {
            return NotFound();
        }

        return View(detalle);
    }
}
