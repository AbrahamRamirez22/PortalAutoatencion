// ============================================================
// CuentaController
// Inicio y cierre de sesión, y recuperación de contraseña.
// Rutas: /Cuenta/Login   /Cuenta/Salir
//        /Cuenta/Recuperar   /Cuenta/RecuperarEnviado   /Cuenta/Restablecer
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
    private readonly IRecuperacionService _recuperacion;
    private readonly IEnvioCorreoService _correo;
    private readonly IWebHostEnvironment _entorno;

    // Los servicios llegan solos (inyección de dependencias, ver Program.cs)
    public CuentaController(
        IAutenticacionService autenticacion,
        IRecuperacionService recuperacion,
        IEnvioCorreoService correo,
        IWebHostEnvironment entorno)
    {
        _autenticacion = autenticacion;
        _recuperacion = recuperacion;
        _correo = correo;
        _entorno = entorno;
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
        var resultado = await _autenticacion.ValidarAsync(model.Correo, model.Password);
        if (resultado.Estado != EstadoLogin.Exitoso)
        {
            ModelState.AddModelError(string.Empty, MensajeError(resultado));
            return View(model);
        }

        var usuario = resultado.Usuario!;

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

    // Mensaje para cada motivo de rechazo del login
    private static string MensajeError(ResultadoLogin resultado) => resultado.Estado switch
    {
        EstadoLogin.Bloqueado =>
            $"Tu cuenta está bloqueada por varios intentos fallidos. Intenta de nuevo en " +
            $"{Math.Max(1, (int)Math.Ceiling((resultado.BloqueadoHasta!.Value - DateTime.Now).TotalMinutes))} minutos " +
            "o restablece tu contraseña.",
        EstadoLogin.Deshabilitado =>
            "Tu acceso al portal está deshabilitado. Comunícate con el área de Operaciones.",
        _ => "Correo o contraseña incorrectos.",
    };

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

    // ============================================================
    // RECUPERACIÓN DE CONTRASEÑA (enlace con token de 15 minutos)
    // ============================================================

    // ------------------------------------------------------------
    // GET /Cuenta/Recuperar
    // Pantalla "¿Olvidaste tu contraseña?".
    // ------------------------------------------------------------
    [HttpGet]
    public IActionResult Recuperar()
    {
        return View(new RecuperarViewModel());
    }

    // ------------------------------------------------------------
    // POST /Cuenta/Recuperar
    // Genera el enlace y lo envía al correo.
    // ------------------------------------------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Recuperar(RecuperarViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Solo hay token si el correo existe...
        var token = await _recuperacion.GenerarTokenAsync(model.Correo);
        if (token is not null)
        {
            var enlace = Url.Action(nameof(Restablecer), "Cuenta", new { token }, Request.Scheme)!;
            await _correo.EnviarRecuperacionAsync(model.Correo.Trim(), enlace);

            // Solo en desarrollo: mostrar el enlace en pantalla para probar sin correo
            if (_entorno.IsDevelopment())
            {
                TempData["EnlacePrueba"] = enlace;
            }
        }

        // ...pero el mensaje es el mismo exista o no (no revela qué correos están registrados)
        return RedirectToAction(nameof(RecuperarEnviado));
    }

    // ------------------------------------------------------------
    // GET /Cuenta/RecuperarEnviado
    // Mensaje "Revisa tu correo".
    // ------------------------------------------------------------
    [HttpGet]
    public IActionResult RecuperarEnviado()
    {
        return View();
    }

    // ------------------------------------------------------------
    // GET /Cuenta/Restablecer?token=...
    // Se abre desde el enlace del correo.
    // ------------------------------------------------------------
    [HttpGet]
    public async Task<IActionResult> Restablecer(string? token)
    {
        var estado = await _recuperacion.VerificarAsync(token);
        if (estado != EstadoToken.Valido)
        {
            return View("EnlaceNoValido", estado);
        }

        return View(new RestablecerViewModel { Token = token! });
    }

    // ------------------------------------------------------------
    // POST /Cuenta/Restablecer
    // Guarda la nueva contraseña y vuelve al login.
    // ------------------------------------------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restablecer(RestablecerViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // El token se revisa otra vez: pudo vencer mientras llenaba el formulario
        if (!await _recuperacion.RestablecerAsync(model.Token, model.Password))
        {
            return View("EnlaceNoValido", await _recuperacion.VerificarAsync(model.Token));
        }

        TempData["Mensaje"] = "Tu contraseña se actualizó. Ya puedes iniciar sesión.";
        return RedirectToAction(nameof(Login));
    }
}
