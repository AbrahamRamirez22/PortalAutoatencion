// ============================================================
// BitacoraController
// Auditoría del portal, solo Administrador. Solo lectura.
//   /Bitacora?desde=&hasta=&modulo=&resultado=&buscar=
// Por defecto muestra los últimos 7 días.
// ============================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Auditoria;
using PortalAutoatencion.Web.Services;

namespace PortalAutoatencion.Web.Controllers;

[Authorize(Roles = Perfiles.Administrador)]
public class BitacoraController : Controller
{
    private const int MaximoFilas = 500;

    private readonly IBitacoraService _bitacora;

    public BitacoraController(IBitacoraService bitacora)
    {
        _bitacora = bitacora;
    }

    // ------------------------------------------------------------
    // GET /Bitacora
    // ------------------------------------------------------------
    public async Task<IActionResult> Index(FiltroBitacora filtro)
    {
        // Sin fechas: últimos 7 días
        if (filtro.Desde is null && filtro.Hasta is null)
            filtro.Desde = DateTime.Today.AddDays(-6);

        var modelo = new BitacoraViewModel
        {
            Filtro = filtro,
            Items = await _bitacora.ObtenerAsync(filtro, MaximoFilas),
            Modulos = await _bitacora.ObtenerModulosAsync()
        };
        return View(modelo);
    }
}
