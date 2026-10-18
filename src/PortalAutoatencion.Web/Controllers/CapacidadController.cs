// ============================================================
// CapacidadController
// Capacidad de atención en muelle (OE4), solo Administrador.
//   /Capacidad                     → horario semanal y excepciones
//   POST /Capacidad/CrearFranja
//   POST /Capacidad/CambiarCapacidad
//   POST /Capacidad/EliminarFranja
//   POST /Capacidad/CrearExcepcion
//   POST /Capacidad/EliminarExcepcion
// Cada acción vuelve a la pantalla con un aviso (TempData).
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Capacidad;
using PortalAutoatencion.Web.Services;

namespace PortalAutoatencion.Web.Controllers;

[Authorize(Roles = Perfiles.Administrador)]
public class CapacidadController : Controller
{
    private readonly ICapacidadService _capacidad;

    public CapacidadController(ICapacidadService capacidad)
    {
        _capacidad = capacidad;
    }

    // Usuario de la sesión (queda como quien registró la excepción)
    private int IdUsuario => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ------------------------------------------------------------
    // GET /Capacidad
    // ------------------------------------------------------------
    public async Task<IActionResult> Index()
    {
        var modelo = new CapacidadViewModel
        {
            Franjas = await _capacidad.ObtenerFranjasAsync(),
            Excepciones = await _capacidad.ObtenerExcepcionesAsync(DateTime.Today)
        };
        return View(modelo);
    }

    // ------------------------------------------------------------
    // Horario semanal
    // ------------------------------------------------------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearFranja(NuevaFranjaForm datos) =>
        Volver(await _capacidad.CrearFranjaAsync(datos));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarCapacidad(int id, int capacidad) =>
        Volver(await _capacidad.CambiarCapacidadAsync(id, capacidad));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarFranja(int id) =>
        Volver(await _capacidad.EliminarFranjaAsync(id));

    // ------------------------------------------------------------
    // Excepciones por fecha
    // ------------------------------------------------------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearExcepcion(NuevaExcepcionForm datos) =>
        Volver(await _capacidad.CrearExcepcionAsync(datos, IdUsuario));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarExcepcion(int id) =>
        Volver(await _capacidad.EliminarExcepcionAsync(id));

    // Muestra el aviso verde o rojo y vuelve a la pantalla
    private IActionResult Volver(ResultadoOperacion resultado)
    {
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Mensaje;
        return RedirectToAction(nameof(Index));
    }
}
