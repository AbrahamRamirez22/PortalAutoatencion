// ============================================================
// ReglasAlertaController
// Reglas de alerta de permanencia aduanera (OE3), solo Administrador.
//   /ReglasAlerta               → reglas y su estado
//   POST /ReglasAlerta/Crear
//   POST /ReglasAlerta/CambiarEstado
// Cada acción vuelve a la pantalla con un aviso (TempData).
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Alertas;
using PortalAutoatencion.Web.Services;

namespace PortalAutoatencion.Web.Controllers;

[Authorize(Roles = Perfiles.Administrador)]
public class ReglasAlertaController : Controller
{
    private readonly IReglaAlertaService _reglas;

    public ReglasAlertaController(IReglaAlertaService reglas)
    {
        _reglas = reglas;
    }

    // ------------------------------------------------------------
    // GET /ReglasAlerta
    // ------------------------------------------------------------
    public async Task<IActionResult> Index()
    {
        var modelo = new ReglaAlertaViewModel { Reglas = await _reglas.ObtenerReglasAsync() };
        return View(modelo);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(int diasAnticipacion) =>
        Volver(await _reglas.CrearReglaAsync(diasAnticipacion));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id, bool activo) =>
        Volver(await _reglas.CambiarEstadoAsync(id, activo));

    // Muestra el aviso verde o rojo y vuelve a la pantalla
    private IActionResult Volver(ResultadoOperacion resultado)
    {
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Mensaje;
        return RedirectToAction(nameof(Index));
    }
}
