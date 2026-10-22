// ============================================================
// ConsultasController
// Registro de consultas tradicionales (OE2), solo Administrador.
//   /Consultas?desde=&hasta=&idCliente=&canal=&tipo=
//   POST /Consultas/Registrar
// Por defecto muestra el mes actual.
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Consultas;
using PortalAutoatencion.Web.Services;

namespace PortalAutoatencion.Web.Controllers;

[Authorize(Roles = Perfiles.Administrador)]
public class ConsultasController : Controller
{
    private readonly IConsultaTradicionalService _consultas;

    public ConsultasController(IConsultaTradicionalService consultas)
    {
        _consultas = consultas;
    }

    // Usuario de la sesión: queda como quien registró la consulta
    private int IdUsuario => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ------------------------------------------------------------
    // GET /Consultas
    // ------------------------------------------------------------
    public async Task<IActionResult> Index([FromQuery] FiltroConsultas filtro)
    {
        // Sin fechas: últimos 30 días
        if (filtro.Desde is null && filtro.Hasta is null)
            filtro.Desde = DateTime.Today.AddDays(-29);

        // Para las tarjetas: los mismos filtros, pero de todos los canales
        var sinCanal = new FiltroConsultas { Desde = filtro.Desde, Hasta = filtro.Hasta, IdCliente = filtro.IdCliente, Tipo = filtro.Tipo };
        var todosLosCanales = await _consultas.ObtenerAsync(sinCanal);

        var modelo = new ConsultasViewModel
        {
            Filtro = filtro,
            Items = await _consultas.ObtenerAsync(filtro),
            Clientes = await _consultas.ObtenerClientesAsync(),
            ConteoPorCanal = todosLosCanales.GroupBy(c => c.Canal).ToDictionary(g => g.Key, g => g.Count())
        };
        return View(modelo);
    }

    // ------------------------------------------------------------
    // POST /Consultas/Registrar
    // ------------------------------------------------------------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(NuevaConsultaForm datos)
    {
        var resultado = await _consultas.RegistrarAsync(datos, IdUsuario);
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Mensaje;
        return RedirectToAction(nameof(Index));
    }
}
