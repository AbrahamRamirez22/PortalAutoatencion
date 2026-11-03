// ============================================================
// CambioPasswordObligatorioFilter
// Si el usuario entró con una contraseña temporal, no lo deja usar
// ninguna pantalla del portal hasta que cree la suya: cualquier
// página (salvo las de Cuenta: cambiar contraseña y cerrar sesión)
// lo devuelve a /Cuenta/CambiarPassword.
// Se registra para todo el portal en Program.cs.
// ============================================================

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace PortalAutoatencion.Web.Filters;

public class CambioPasswordObligatorioFilter : IActionFilter
{
    // Marca que se guarda en la cookie de sesión al iniciar sesión con una contraseña temporal
    public const string Claim = "RequiereCambioPassword";

    public void OnActionExecuting(ActionExecutingContext context)
    {
        var usuario = context.HttpContext.User;
        if (usuario.Identity?.IsAuthenticated != true || !usuario.HasClaim(Claim, "true"))
        {
            return;
        }

        if (context.RouteData.Values["controller"] as string == "Cuenta")
        {
            return;
        }

        context.Result = new RedirectToActionResult("CambiarPassword", "Cuenta", null);
    }

    public void OnActionExecuted(ActionExecutedContext context) { }
}
