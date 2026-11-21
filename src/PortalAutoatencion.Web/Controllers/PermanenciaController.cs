// ============================================================
// PermanenciaController
// Control de permanencia aduanera (OE3), solo Administrador.
// Solo lectura: las alertas las envía el proceso automático
// según las Reglas de alerta.
//   /Permanencia?idCliente=&estado=&buscar=
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Permanencia;
using PortalAutoatencion.Web.Services;

namespace PortalAutoatencion.Web.Controllers;

[Authorize(Roles = Perfiles.Administrador)]
public class PermanenciaController : Controller
{
    private readonly IPermanenciaService _permanencia;

    public PermanenciaController(IPermanenciaService permanencia)
    {
        _permanencia = permanencia;
    }

    // ------------------------------------------------------------
    // GET /Permanencia
    // ------------------------------------------------------------
    public async Task<IActionResult> Index([FromQuery] FiltroPermanencia filtro)
    {
        // Todas (para el resumen) y las filtradas (para la tabla)
        var todas = await _permanencia.ObtenerAsync(filtro);
        var hace30 = DateTime.Today.AddDays(-30);

        var modelo = new PermanenciaViewModel
        {
            Filtro = filtro,
            //Items = await _permanencia.ObtenerAsync(filtro),
            Items = todas,
            Clientes = await _permanencia.ObtenerClientesAsync(),
            TotalOrdenes = todas.Count,
            PorVencer = todas.Count(i => i.Estado == EstadoAduanero.PorVencer),
            Vencidas = todas.Count(i => i.Estado == EstadoAduanero.Vencido),
            AlertasUltimos30Dias = todas.Sum(i => i.Alertas.Count(a => a.FechaAlerta >= hace30))
        };

        return View(modelo);
    }
}
