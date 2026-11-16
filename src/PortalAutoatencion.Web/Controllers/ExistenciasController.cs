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

        // 2. Una única consulta base a SQL Server (evita doble consulta y doble bitácora)
        var lotes = await _existencias.ObtenerExistenciasAsync(idCliente);

        // 3. Todas las órdenes (para las tarjetas de resumen superior)
        var todas = OrdenExistencia.Agrupar(lotes);

        // 4. Filtrado en memoria para la tabla principal
        IEnumerable<ExistenciaItem> lotesFiltrados = lotes;

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            lotesFiltrados = lotesFiltrados.Where(x =>
                x.Producto.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                x.CodigoProducto.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(x.Lote) && x.Lote.Contains(texto, StringComparison.OrdinalIgnoreCase)) ||
                x.NumeroOrdenIngreso.Contains(texto, StringComparison.OrdinalIgnoreCase));
        }

        if (filtro.Tipo == "Aduanero")
            lotesFiltrados = lotesFiltrados.Where(x => x.EsAduanero);
        else if (filtro.Tipo == "Nacionalizado")
            lotesFiltrados = lotesFiltrados.Where(x => !x.EsAduanero);

        if (!string.IsNullOrEmpty(filtro.Estado))
            lotesFiltrados = lotesFiltrados.Where(x => x.Estado == filtro.Estado);

        var filtradas = OrdenExistencia.Agrupar(lotesFiltrados);

        // 5. Armar la pantalla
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