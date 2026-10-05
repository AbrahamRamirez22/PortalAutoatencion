// ============================================================
// ExistenciasController
// Consulta de existencias del cliente (EDT 3.4) con el plazo
// de permanencia aduanera de cada producto (EDT 3.7).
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
    public IActionResult Index([FromQuery] ExistenciasFiltro filtro)
    {
        // 1. Cliente de la sesión (nunca de la URL)
        var idCliente = int.Parse(User.FindFirstValue("IdCliente")!);
        var todas = _existencias.ObtenerExistencias(idCliente);

        // 2. Aplicar filtros
        IEnumerable<ExistenciaItem> resultado = todas;

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            resultado = resultado.Where(e =>
                e.Producto.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                e.CodigoProducto.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                (e.NumeroLote ?? "").Contains(texto, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrEmpty(filtro.Estado))
        {
            resultado = resultado.Where(e => e.Estado == filtro.Estado);
        }

        if (filtro.Tipo == "Aduanero")
        {
            resultado = resultado.Where(e => e.EsAduanero);
        }
        else if (filtro.Tipo == "Nacionalizado")
        {
            resultado = resultado.Where(e => !e.EsAduanero);
        }

        // 3. Armar la pantalla: los más urgentes primero, luego los nacionalizados
        var modelo = new ExistenciasViewModel
        {
            Filtro = filtro,
            TotalLotes = todas.Count,
            LotesPorVencer = todas.Count(e => e.Estado == EstadoAduanero.PorVencer),
            LotesVencidos = todas.Count(e => e.Estado == EstadoAduanero.Vencido),
            Items = resultado
                .OrderBy(e => e.DiasRestantes ?? int.MaxValue)
                .ToList(),
        };

        return View(modelo);
    }
}
