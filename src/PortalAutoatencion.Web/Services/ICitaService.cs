// ============================================================
// ICitaService
// Contrato de las citas de atención en muelle (OE4).
// Ya es asíncrono (Task) para que el backend lo implemente
// directo con Entity Framework (CitaServiceSql de Carlos).
// - Ahora: CitaServiceFake (datos de prueba)
// - Después: CitaServiceSql (reserva con sp_getapplock)
// ============================================================

using PortalAutoatencion.Web.Models.Citas;

namespace PortalAutoatencion.Web.Services;

public interface ICitaService
{
    // --- Cliente ---
    Task<List<CitaFila>> ObtenerCitasClienteAsync(int idCliente, CitasFiltro filtro);
    Task<List<FranjaDisponible>> ObtenerFranjasAsync(DateTime fecha);
    Task<ResultadoCita> SolicitarAsync(int idCliente, int idUsuario, NuevaCitaViewModel datos);
    Task<ResultadoCita> CancelarAsync(int idCliente, int idCita);

    // --- Operaciones (todos los clientes) ---
    Task<List<CitaFila>> ObtenerCitasAsync(CitasFiltro filtro);
    Task<ResultadoCita> CambiarEstadoAsync(int idCita, string nuevoEstado, int idUsuarioRevisa, string? motivo);
}

// Resultado de una acción: si salió bien, o el motivo si no
public record ResultadoCita(bool Exito, string Mensaje, string? Codigo = null)
{
    public static ResultadoCita Ok(string mensaje, string? codigo = null) => new(true, mensaje, codigo);
    public static ResultadoCita Error(string mensaje) => new(false, mensaje);
}
