// ============================================================
// ExistenciasController
// Consulta de existencias del cliente (EDT 3.4) con el plazo
// de permanencia aduanera de cada orden de ingreso (EDT 3.7).
// Ruta: /Existencias
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Existencias;
using PortalAutoatencion.Web.Services;

namespace PortalAutoatencion.Web.Controllers;

[Authorize(Roles = Perfiles.Cliente)] // solo clientes
public class ExistenciasController : Controller
{
    private readonly IExistenciaService _existencias;

    public ExistenciasController(IExistenciaService existencias)
    {
        _existencias = existencias;
    }

    // ------------------------------------------------------------
    // GET /Existencias?buscar=...&estado=...&tipo=...
    // ------------------------------------------------------------
    public async Task<IActionResult> Index([FromQuery] ExistenciasFiltro filtro)
    {
        // 1. Cliente de la sesión (nunca de la URL)
        var idCliente = int.Parse(User.FindFirstValue("IdCliente")!);

        // 2. Todas (para el resumen) y las filtradas (para la tabla), agrupadas por orden
        var todas = OrdenExistencia.Agrupar(await _existencias.ObtenerExistenciasAsync(idCliente));
        var filtradas = OrdenExistencia.Agrupar(await _existencias.ObtenerExistenciasAsync(idCliente, filtro));

        // 3. Armar la pantalla
        var modelo = new ExistenciasViewModel
        {
            Filtro = filtro,
            TotalOrdenes = todas.Count,
            OrdenesPorVencer = todas.Count(o => o.Estado == EstadoAduanero.PorVencer),
            OrdenesVencidas = todas.Count(o => o.Estado == EstadoAduanero.Vencido),
            Ordenes = filtradas,
        };

        return View(modelo);
    }
}
