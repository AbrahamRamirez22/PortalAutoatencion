// ============================================================
// BitacoraServiceFake
// Implementación de prueba de IBitacoraService.
// Genera eventos de ejemplo de los últimos 7 días con los
// usuarios de DatosPrueba (inicios de sesión, consultas, citas...).
// ============================================================

using PortalAutoatencion.Web.Models.Auditoria;

namespace PortalAutoatencion.Web.Services.Fake;

public class BitacoraServiceFake : IBitacoraService
{
    private static readonly List<BitacoraItem> Eventos = CrearEventos();

    public Task<List<BitacoraItem>> ObtenerAsync(FiltroBitacora filtro, int maximo)
    {
        var eventos = Eventos.AsEnumerable();

        if (filtro.Desde is not null) eventos = eventos.Where(e => e.FechaHora.Date >= filtro.Desde.Value.Date);
        if (filtro.Hasta is not null) eventos = eventos.Where(e => e.FechaHora.Date <= filtro.Hasta.Value.Date);
        if (!string.IsNullOrWhiteSpace(filtro.Modulo)) eventos = eventos.Where(e => e.Modulo == filtro.Modulo);
        if (!string.IsNullOrWhiteSpace(filtro.Resultado)) eventos = eventos.Where(e => e.Resultado == filtro.Resultado);
        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            eventos = eventos.Where(e =>
                e.Usuario.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                e.Accion.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
                (e.Detalle?.Contains(texto, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        // Lo más reciente primero, con un tope para no cargar miles de filas
        return Task.FromResult(eventos.OrderByDescending(e => e.FechaHora).Take(maximo).ToList());
    }

    public Task<List<string>> ObtenerModulosAsync() =>
        Task.FromResult(Eventos.Select(e => e.Modulo).Distinct().Order().ToList());

    // ------------------------------------------------------------
    // Eventos de ejemplo: (días atrás, hora, usuario, módulo, acción, resultado, IP, detalle)
    // ------------------------------------------------------------
    private static List<BitacoraItem> CrearEventos()
    {
        var hoy = DateTime.Today;
        (int Dias, string Hora, string Usuario, string Modulo, string Accion, bool Ok, string Ip, string? Detalle)[] datos =
        [
            (6, "08:12", "admin@portal.pe",    "Autenticación", "Iniciar sesión",        true,  "190.42.18.7",   null),
            (6, "08:40", "admin@portal.pe",    "Citas",         "Aprobar cita",          true,  "190.42.18.7",   "CIT-00000001"),
            (6, "09:05", "cliente@alicorp.pe", "Autenticación", "Iniciar sesión",        false, "181.65.200.14", "Contraseña incorrecta"),
            (6, "09:06", "cliente@alicorp.pe", "Autenticación", "Iniciar sesión",        true,  "181.65.200.14", null),
            (6, "09:10", "cliente@alicorp.pe", "Existencias",   "Consultar existencias", true,  "181.65.200.14", null),
            (5, "10:22", "cliente@gloria.pe",  "Autenticación", "Iniciar sesión",        true,  "200.48.75.3",   null),
            (5, "10:25", "cliente@gloria.pe",  "Facturas",      "Descargar PDF",         true,  "200.48.75.3",   "F001-00016010"),
            (5, "10:31", "cliente@gloria.pe",  "Citas",         "Solicitar cita",        true,  "200.48.75.3",   "CIT-00000006"),
            (5, "15:47", "almacen@portal.pe",  "Autenticación", "Iniciar sesión",        true,  "190.42.18.9",   null),
            (5, "16:20", "almacen@portal.pe",  "Citas",         "Marcar atendida",       true,  "190.42.18.9",   "CIT-00000002"),
            (4, "07:58", "ventas@desconocido.com", "Autenticación", "Iniciar sesión",    false, "45.177.12.90",  "Usuario no registrado"),
            (4, "09:15", "cliente@alicorp.pe", "Autenticación", "Recuperar contraseña",  true,  "181.65.200.14", "Enlace enviado"),
            (4, "09:18", "cliente@alicorp.pe", "Autenticación", "Cambiar contraseña",    true,  "181.65.200.14", null),
            (4, "09:22", "cliente@alicorp.pe", "Ingresos",      "Consultar ingresos",    true,  "181.65.200.14", null),
            (3, "11:03", "admin@portal.pe",    "Configuración", "Cambiar capacidad",     true,  "190.42.18.7",   "Lunes 16:00 – 18:00"),
            (3, "11:40", "admin@portal.pe",    "Citas",         "Rechazar cita",         true,  "190.42.18.7",   "CIT-00000005 · Placa no coincide con la guía"),
            (3, "14:12", "cliente@gloria.pe",  "Existencias",   "Consultar existencias", true,  "200.48.75.3",   null),
            (2, "08:30", "cliente@alicorp.pe", "Autenticación", "Iniciar sesión",        false, "181.65.200.14", "Contraseña incorrecta"),
            (2, "08:31", "cliente@alicorp.pe", "Autenticación", "Iniciar sesión",        true,  "181.65.200.14", null),
            (2, "08:35", "cliente@alicorp.pe", "Despachos",     "Consultar despachos",   true,  "181.65.200.14", null),
            (2, "08:41", "cliente@alicorp.pe", "Estado de cuenta", "Consultar estado de cuenta", true, "181.65.200.14", "PEN"),
            (2, "17:05", "almacen@portal.pe",  "Citas",         "Marcar no asistió",     true,  "190.42.18.9",   "CIT-00000003"),
            (1, "09:00", "admin@portal.pe",    "Usuarios",      "Crear usuario",         true,  "190.42.18.7",   "cliente@gloria.pe"),
            (1, "09:44", "cliente@gloria.pe",  "Facturas",      "Descargar PDF",         false, "200.48.75.3",   "PDF no disponible"),
            (1, "10:15", "cliente@alicorp.pe", "Citas",         "Solicitar cita",        true,  "181.65.200.14", "CIT-00000007"),
            (0, "08:05", "admin@portal.pe",    "Autenticación", "Iniciar sesión",        true,  "190.42.18.7",   null),
            (0, "08:20", "admin@portal.pe",    "Configuración", "Crear regla de alerta", true,  "190.42.18.7",   "60 días"),
            (0, "08:52", "cliente@alicorp.pe", "Existencias",   "Consultar existencias", true,  "181.65.200.14", null),
        ];

        long id = 1;
        return datos.Select(d => new BitacoraItem
        {
            IdBitacora = id++,
            FechaHora = hoy.AddDays(-d.Dias).Add(TimeSpan.Parse(d.Hora)),
            Usuario = d.Usuario,
            Modulo = d.Modulo,
            Accion = d.Accion,
            Resultado = d.Ok ? ResultadoBitacora.Exito : ResultadoBitacora.Fallido,
            DireccionIp = d.Ip,
            Detalle = d.Detalle
        }).ToList();
    }

    public Task<bool> CrearBitacoraAsync(int idUsuario, string usuarioIntentado, string accion, string modulo, string entidadAfectada, string registroAfectadoId, string resultado, string detalle)
    {
        return Task.FromResult(true);   // con datos de prueba no se guarda nada
    }

    public Task<bool> CrearBitacoraAsync(string accion, string modulo, string entidadAfectada, string registroAfectadoId, string resultado, string detalle, int? idUsuarioManual = null, string? usuarioManual = null)
    {
        return Task.FromResult(true);   // con datos de prueba no se guarda nada
    }
}
