// ============================================================
// CuentaController
// Inicio y cierre de sesión del portal.
// Rutas: /Cuenta/Login   /Cuenta/Salir
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Services;

namespace PortalAutoatencion.Web.Controllers;

[AllowAnonymous] // el login debe verse sin haber iniciado sesión
public class CuentaController : Controller
{
    private readonly IAutenticacionService _autenticacion;

    // El servicio llega solo (inyección de dependencias, ver Program.cs)
    public CuentaController(IAutenticacionService autenticacion)
    {
        _autenticacion = autenticacion;
    }

    // ------------------------------------------------------------
    // GET /Cuenta/Login
    // Muestra el formulario vacío.
    // ------------------------------------------------------------
    [HttpGet]
    public IActionResult Login()
    {
        // Si ya inició sesión, no tiene sentido mostrar el login
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel());
    }

    // ------------------------------------------------------------
    // POST /Cuenta/Login
    // Valida las credenciales e inicia la sesión.
    // ------------------------------------------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        // 1. Campos vacíos → vuelve a la pantalla con los errores
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // 2. Validar usuario y contraseña
        var usuario = _autenticacion.Validar(model.Correo, model.Password);
        if (usuario is null)
        {
            ModelState.AddModelError(string.Empty, "Correo o contraseña incorrectos.");
            return View(model);
        }

        // 3. Datos que se guardan en la cookie de sesión (claims)
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.IdUsuarioPortal.ToString()),
            new(ClaimTypes.Name, usuario.NombreCompleto),
            new(ClaimTypes.Email, usuario.Correo),
            new(ClaimTypes.Role, usuario.Perfil),
        };

        if (usuario.IdCliente is not null)
        {
            claims.Add(new("IdCliente", usuario.IdCliente.Value.ToString()));
            claims.Add(new("NombreCliente", usuario.NombreCliente ?? ""));
        }

        var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        // 4. Crear la sesión ("Recordarme" = la cookie sobrevive al cerrar el navegador)
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidad),
            new AuthenticationProperties { IsPersistent = model.Recordarme });

        return RedirectToAction("Index", "Home");
    }

    // ------------------------------------------------------------
    // POST /Cuenta/Salir
    // Cierra la sesión y vuelve al login.
    // ------------------------------------------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Salir()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }
}
