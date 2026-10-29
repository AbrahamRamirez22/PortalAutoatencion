// ============================================================
// ReportesController
// Reportes programados (OE1), solo Administrador.
//   /Reportes?idCliente=        → reportes con su último envío
//   POST /Reportes/Crear
//   POST /Reportes/CambiarEstado → pausar / reactivar
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Reportes;
using PortalAutoatencion.Web.Services;

namespace PortalAutoatencion.Web.Controllers;

[Authorize(Roles = Perfiles.Administrador)]
public class ReportesController : Controller
{
    private readonly IReporteProgramadoService _reportes;

    public ReportesController(IReporteProgramadoService reportes)
    {
        _reportes = reportes;
    }

    // ------------------------------------------------------------
    // GET /Reportes
    // ------------------------------------------------------------
    public async Task<IActionResult> Index(int? idCliente)
    {
        var modelo = new ReportesViewModel
        {
            Reportes = await _reportes.ObtenerAsync(idCliente),
            Clientes = await _reportes.ObtenerClientesAsync(),
            IdCliente = idCliente
        };
        return View(modelo);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(NuevoReporteForm datos) =>
        Volver(await _reportes.CrearAsync(datos));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id, bool activo) =>
        Volver(await _reportes.CambiarEstadoAsync(id, activo));

    // Muestra el aviso verde o rojo y vuelve a la lista
    private IActionResult Volver(ResultadoOperacion resultado)
    {
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Mensaje;
        return RedirectToAction(nameof(Index));
    }
}
