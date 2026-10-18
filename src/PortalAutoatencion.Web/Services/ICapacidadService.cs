// ============================================================
// ICapacidadService
// Contrato de la configuración de capacidad de atención.
// - Ahora: CapacidadServiceFake (datos de prueba)
// - Después: CapacidadServiceSql (FranjaHoraria y
//   ExcepcionFranjaHoraria de la BD)
// Asíncrono (Task): el servidor no se queda bloqueado esperando
// a la base de datos y puede atender a otros usuarios mientras tanto.
// ============================================================

using PortalAutoatencion.Web.Models.Capacidad;

namespace PortalAutoatencion.Web.Services;

public interface ICapacidadService
{
    // --- Horario semanal ---
    Task<List<FranjaHorariaItem>> ObtenerFranjasAsync();
    Task<ResultadoOperacion> CrearFranjaAsync(NuevaFranjaForm datos);
    Task<ResultadoOperacion> CambiarCapacidadAsync(int idFranjaHoraria, int capacidad);
    Task<ResultadoOperacion> EliminarFranjaAsync(int idFranjaHoraria);   // solo si no tiene citas

    // --- Excepciones por fecha ---
    Task<List<ExcepcionItem>> ObtenerExcepcionesAsync(DateTime desde);
    Task<ResultadoOperacion> CrearExcepcionAsync(NuevaExcepcionForm datos, int idUsuarioRegistro);
    Task<ResultadoOperacion> EliminarExcepcionAsync(int idExcepcion);
}

// Resultado de una acción de configuración: si salió bien, o el motivo si no
public record ResultadoOperacion(bool Exito, string Mensaje)
{
    public static ResultadoOperacion Ok(string mensaje) => new(true, mensaje);
    public static ResultadoOperacion Error(string mensaje) => new(false, mensaje);
}
