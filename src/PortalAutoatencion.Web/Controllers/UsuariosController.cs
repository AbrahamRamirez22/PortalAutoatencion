// ============================================================
// UsuariosController
// Administración de usuarios del portal, solo Administrador.
//   /Usuarios?buscar=&perfil=     → lista con filtros
//   POST /Usuarios/Crear
//   POST /Usuarios/CambiarEstado  → activar / desactivar
//   POST /Usuarios/Desbloquear
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Usuarios;
using PortalAutoatencion.Web.Services;

namespace PortalAutoatencion.Web.Controllers;

[Authorize(Roles = Perfiles.Administrador)]
public class UsuariosController : Controller
{
    private readonly IUsuarioService _usuarios;

    public UsuariosController(IUsuarioService usuarios)
    {
        _usuarios = usuarios;
    }

    // Usuario de la sesión (nunca de la URL)
    private int IdUsuario => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ------------------------------------------------------------
    // GET /Usuarios
    // ------------------------------------------------------------
    public async Task<IActionResult> Index(string? buscar, string? perfil)
    {
        var modelo = new UsuariosViewModel
        {
            Items = await _usuarios.ObtenerUsuariosAsync(buscar, perfil),
            Total = await _usuarios.ContarUsuariosAsync(),
            TotalEmpresas = await _usuarios.ContarEmpresasAsync(),
            Empresas = await _usuarios.ObtenerEmpresasAsync(),
            Buscar = buscar,
            Perfil = perfil,
            IdUsuarioSesion = IdUsuario
        };
        return View(modelo);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(NuevoUsuarioForm datos) =>
        Volver(await _usuarios.CrearAsync(datos));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id, bool activo)
    {
        // El administrador no puede desactivar su propia cuenta
        if (id == IdUsuario && !activo)
            return Volver(ResultadoOperacion.Error("No puedes desactivar tu propia cuenta."));

        return Volver(await _usuarios.CambiarEstadoAsync(id, activo));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Desbloquear(int id) =>
        Volver(await _usuarios.DesbloquearAsync(id));

    // Muestra el aviso verde o rojo y vuelve a la lista
    private IActionResult Volver(ResultadoOperacion resultado)
    {
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Mensaje;
        return RedirectToAction(nameof(Index));
    }
}
