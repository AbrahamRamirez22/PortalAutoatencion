// ============================================================
// CuentaController
// Inicio y cierre de sesión, y recuperación de contraseña.
// Rutas: /Cuenta/Login   /Cuenta/Salir   /Cuenta/CambiarPassword
//        /Cuenta/Recuperar   /Cuenta/RecuperarEnviado   /Cuenta/Restablecer
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Filters;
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
    private readonly ILogger<CuentaController> _log;

    // Los servicios llegan solos (inyección de dependencias, ver Program.cs)
    public CuentaController(
        IAutenticacionService autenticacion,
        IRecuperacionService recuperacion,
        IEnvioCorreoService correo,
        IWebHostEnvironment entorno,
        ILogger<CuentaController> log)
    {
        _autenticacion = autenticacion;
        _recuperacion = recuperacion;
        _correo = correo;
        _entorno = entorno;
        _log = log;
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

        // Entró con contraseña temporal: queda marcado hasta que cree la suya
        if (usuario.RequiereCambioPassword)
        {
            claims.Add(new(CambioPasswordObligatorioFilter.Claim, "true"));
        }

        var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        // 4. Crear la sesión ("Recordarme" = la cookie sobrevive al cerrar el navegador)
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidad),
            new AuthenticationProperties { IsPersistent = model.Recordarme });

        if (usuario.RequiereCambioPassword)
        {
            return RedirectToAction(nameof(CambiarPassword));
        }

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
    // CONTRASEÑA TEMPORAL (usuario creado por el administrador)
    // ============================================================

    // ------------------------------------------------------------
    // GET /Cuenta/CambiarPassword
    // Pantalla "Crea tu propia contraseña".
    // ------------------------------------------------------------
    [HttpGet]
    public IActionResult CambiarPassword()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToAction(nameof(Login));
        }

        return View(new CambiarPasswordViewModel());
    }

    // ------------------------------------------------------------
    // POST /Cuenta/CambiarPassword
    // Guarda la nueva contraseña, cierra la sesión y vuelve al login
    // para que entre con su contraseña propia.
    // ------------------------------------------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarPassword(CambiarPasswordViewModel model)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToAction(nameof(Login));
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var idUsuario = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!await _autenticacion.CambiarPasswordAsync(idUsuario, model.Password))
        {
            ModelState.AddModelError(string.Empty, "No se pudo guardar tu contraseña. Comunícate con el área de Operaciones.");
            return View(model);
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Mensaje"] = "Tu contraseña se guardó. Ingresa con tu nueva contraseña.";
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
            try
            {
                await _correo.EnviarRecuperacionAsync(model.Correo.Trim(), enlace, 0);   // 0: el id del usuario lo registra RecuperacionServiceSql
            }
            catch (Exception ex)
            {
                // Si el correo falla, no se muestra un error técnico: el mensaje sigue siendo el mismo
                _log.LogError(ex, "No se pudo enviar el correo de recuperación");
            }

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
