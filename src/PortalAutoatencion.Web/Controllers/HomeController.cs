// ============================================================
// HomeController
// Página principal: muestra el tablero según el perfil.
// - Cliente Depositante  → tablero del cliente
// - Administrador        → tablero de operaciones
// - Operador de Almacén  → citas del día
// ============================================================

using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Services;

namespace PortalAutoatencion.Web.Controllers;

public class HomeController : Controller
{
    private readonly ITableroService _tablero;

    public HomeController(ITableroService tablero)
    {
        _tablero = tablero;
    }

    // ------------------------------------------------------------
    // GET /  (Tablero)
    // ------------------------------------------------------------
    public async Task<IActionResult> Index(DateTime? desde, DateTime? hasta)
    {
        if (User.IsInRole(Perfiles.Cliente))
        {
            // El IdCliente sale de la sesión, nunca de la pantalla
            var idCliente = int.Parse(User.FindFirstValue("IdCliente")!);
            return View("TableroCliente", await _tablero.ObtenerTableroClienteAsync(idCliente));
        }

        if (User.IsInRole(Perfiles.OperadorAlmacen))
        {
            return View("TableroAlmacen", await _tablero.ObtenerTableroAlmacenAsync());
        }

        // Si el usuario puso las fechas al revés, se intercambian
        if (desde.HasValue && hasta.HasValue && desde > hasta)
            (desde, hasta) = (hasta, desde);

        return View("TableroOperaciones", await _tablero.ObtenerTableroOperacionesAsync(desde, hasta));
    }

    // ------------------------------------------------------------
    // GET /Home/Estado?codigo=404  (no encontrado, sin permiso, etc.)
    // ------------------------------------------------------------
    [AllowAnonymous]
    public IActionResult Estado(int codigo)
    {
        return View(codigo);
    }

    // ------------------------------------------------------------
    // GET /Home/SinPermiso  (el perfil no puede ver esa página)
    // ------------------------------------------------------------
    [AllowAnonymous]
    public IActionResult SinPermiso()
    {
        Response.StatusCode = 403;
        return View("Estado", 403);
    }

    // ------------------------------------------------------------
    // GET /Home/Error  (página de error, visible sin sesión)
    // ------------------------------------------------------------
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
