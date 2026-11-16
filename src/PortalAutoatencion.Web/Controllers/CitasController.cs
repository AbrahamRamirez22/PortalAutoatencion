// ============================================================
// CitasController
// Citas de atención en muelle (OE4).
// Cliente:
//   /Citas              → mis citas
//   /Citas/Nueva        → solicitar cita (elige día, franja y vehículo)
//   POST /Citas/Cancelar
// Operaciones (Administrador y Operador):
//   /Citas/Gestion      → todas las citas con acciones
//   /Citas/Registrar    → (Administrador) registrar una cita pedida por correo o WhatsApp
//   POST /Citas/CambiarEstado
//     - Administrador: aprobar / rechazar (con motivo)
//     - Ambos: marcar atendida / no asistió (el día de la cita)
// ============================================================

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Citas;
using PortalAutoatencion.Web.Services;

namespace PortalAutoatencion.Web.Controllers;

public class CitasController : Controller
{
    private const string Internos = Perfiles.Administrador + "," + Perfiles.OperadorAlmacen;

    private readonly ICitaService _citas;
    private readonly IUsuarioService _usuarios;   // lista de clientes con portal activo

    public CitasController(ICitaService citas, IUsuarioService usuarios)
    {
        _citas = citas;
        _usuarios = usuarios;
    }

    // Datos de la sesión (nunca de la URL)
    private int IdCliente => int.Parse(User.FindFirstValue("IdCliente")!);
    private int IdUsuario => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ============================================================
    // CLIENTE
    // ============================================================

    // ------------------------------------------------------------
    // GET /Citas — el menú lleva aquí a todos; los internos van a Gestión
    // ------------------------------------------------------------
    public async Task<IActionResult> Index([FromQuery] CitasFiltro filtro)
    {
        if (!User.IsInRole(Perfiles.Cliente))
        {
            return RedirectToAction(nameof(Gestion));
        }

        var citas = await _citas.ObtenerCitasClienteAsync(IdCliente, filtro);
        return View(new MisCitasViewModel { Filtro = filtro, Items = citas });
    }

    // ------------------------------------------------------------
    // GET /Citas/Nueva?fecha=2026-10-20
    // ------------------------------------------------------------
    [Authorize(Roles = Perfiles.Cliente)]
    public async Task<IActionResult> Nueva(DateTime? fecha)
    {
        var modelo = new NuevaCitaViewModel { Fecha = (fecha ?? HoraPeru.Hoy.AddDays(1)).Date };
        modelo.Franjas = await _citas.ObtenerFranjasAsync(modelo.Fecha.Value);
        return View(modelo);
    }

    // ------------------------------------------------------------
    // POST /Citas/Nueva
    // ------------------------------------------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Perfiles.Cliente)]
    public async Task<IActionResult> Nueva(NuevaCitaViewModel modelo)
    {
        modelo.Canal = CanalCita.Portal;   // el cliente siempre pide por el portal

        if (ModelState.IsValid)
        {
            var resultado = await _citas.SolicitarAsync(IdCliente, IdUsuario, modelo);
            if (resultado.Exito)
            {
                TempData["Exito"] = resultado.Mensaje;
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
        }

        // Volver a mostrar el formulario con los cupos actualizados
        modelo.Franjas = await _citas.ObtenerFranjasAsync((modelo.Fecha ?? HoraPeru.Hoy).Date);
        return View(modelo);
    }

    // ------------------------------------------------------------
    // POST /Citas/Cancelar
    // ------------------------------------------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Perfiles.Cliente)]
    public async Task<IActionResult> Cancelar(int id)
    {
        var resultado = await _citas.CancelarAsync(IdCliente, id);
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Mensaje;
        return RedirectToAction(nameof(Index));
    }

    // ============================================================
    // OPERACIONES
    // ============================================================

    // ------------------------------------------------------------
    // GET /Citas/Gestion?buscar=...&desde=...&hasta=...&estado=...
    // ------------------------------------------------------------
    [Authorize(Roles = Internos)]
    public async Task<IActionResult> Gestion([FromQuery] CitasFiltro filtro)
    {
        var hoyPeru = HoraPeru.Hoy;

        // Sin filtros: desde hoy en adelante (hora de Perú)
        if (filtro.Desde is null && filtro.Hasta is null && string.IsNullOrEmpty(filtro.Estado) && string.IsNullOrEmpty(filtro.Buscar))
        {
            filtro.Desde = hoyPeru;
        }

        var citas = await _citas.ObtenerCitasAsync(filtro);
        var todas = await _citas.ObtenerCitasAsync(new CitasFiltro());

        return View(new GestionCitasViewModel
        {
            Filtro = filtro,
            Items = citas,
            EsAdministrador = User.IsInRole(Perfiles.Administrador),
            PorRevisar = todas.Count(c => c.Estado == EstadoCita.Pendiente),
            PorAtenderHoy = todas.Count(c => c.Fecha.Date == hoyPeru && c.Estado == EstadoCita.Aprobada),
            AtendidasHoy = todas.Count(c => c.Fecha.Date == hoyPeru && c.Estado == EstadoCita.Atendida),
        });
    }

    // ------------------------------------------------------------
    // GET /Citas/Registrar?fecha=2026-11-05
    // El cliente pidió la cita por correo o WhatsApp y Operaciones
    // la registra en su nombre (cuenta para el PCL del OE4).
    // ------------------------------------------------------------
    [Authorize(Roles = Perfiles.Administrador)]
    public async Task<IActionResult> Registrar(DateTime? fecha)
    {
        var modelo = new RegistrarCitaViewModel { Fecha = (fecha ?? HoraPeru.Hoy.AddDays(1)).Date };
        await PrepararRegistro(modelo);
        return View(modelo);
    }

    // ------------------------------------------------------------
    // POST /Citas/Registrar
    // ------------------------------------------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Perfiles.Administrador)]
    public async Task<IActionResult> Registrar(RegistrarCitaViewModel modelo)
    {
        if (!CanalCita.Externos.Contains(modelo.Canal))
        {
            ModelState.AddModelError(nameof(modelo.Canal), "Elige si la pidió por correo o por WhatsApp.");
        }

        if (ModelState.IsValid)
        {
            var resultado = await _citas.SolicitarAsync(modelo.IdCliente!.Value, IdUsuario, modelo);
            if (resultado.Exito)
            {
                TempData["Exito"] = resultado.Mensaje;
                return RedirectToAction(nameof(Gestion));
            }
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
        }

        await PrepararRegistro(modelo);
        return View(modelo);
    }

    // Clientes y cupos del día para pintar el formulario
    private async Task PrepararRegistro(RegistrarCitaViewModel modelo)
    {
        modelo.Clientes = await _usuarios.ObtenerEmpresasAsync();
        modelo.Franjas = await _citas.ObtenerFranjasAsync((modelo.Fecha ?? HoraPeru.Hoy).Date);
    }

    // ------------------------------------------------------------
    // POST /Citas/CambiarEstado
    // ------------------------------------------------------------
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Internos)]
    public async Task<IActionResult> CambiarEstado(int id, string estado, string? motivo, string? volverA)
    {
        // Aprobar y rechazar: solo el Administrador de Operaciones
        if ((estado == EstadoCita.Aprobada || estado == EstadoCita.Rechazada) && !User.IsInRole(Perfiles.Administrador))
        {
            return Forbid();
        }

        var resultado = await _citas.CambiarEstadoAsync(id, estado, IdUsuario, motivo);
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Mensaje;

        // Volver a la misma lista (con sus filtros) o al tablero
        return Url.IsLocalUrl(volverA) ? Redirect(volverA!) : RedirectToAction(nameof(Gestion));
    }
}