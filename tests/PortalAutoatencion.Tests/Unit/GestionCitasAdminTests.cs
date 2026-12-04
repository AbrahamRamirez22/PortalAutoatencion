// ============================================================
// GestionCitasAdminTests
// PU-04 · Acciones permitidas según el estado de la cita
// Trazabilidad: CU07 Gestionar citas · RN01–RN06 (flujo de revisión
// y atención; estados terminales inmutables) · CU06 A9 (cancelación)
// Prueba las reglas de CitaFila:
//  - PuedeRevisar  (aprobar / rechazar): solo Pendiente.
//  - PuedeAtender  (Atendida / No asistió): solo Aprobada y con
//                  fecha de hoy o pasada.
//  - PuedeCancelar: Pendiente o Aprobada, y la cita aún no llega.
// Las fechas se arman con HoraPeru.Hoy ± días, igual que el portal.
// ============================================================

using PortalAutoatencion.Web.Models.Citas;

namespace PortalAutoatencion.Tests.Unit;

public class GestionCitasAdminTests
{
    // Crea una cita a "dias" de hoy (negativo = pasada, positivo = futura)
    private static CitaFila Cita(string estado, int dias) => new()
    {
        Estado = estado,
        Fecha = HoraPeru.Hoy.AddDays(dias),
        HoraInicio = new TimeSpan(9, 0, 0),
        HoraFin = new TimeSpan(10, 0, 0)
    };

    // --- 1) Revisar (aprobar / rechazar) ---
    [Theory]
    [InlineData(EstadoCita.Pendiente, true)]
    [InlineData(EstadoCita.Aprobada, false)]
    [InlineData(EstadoCita.Rechazada, false)]   // terminal
    [InlineData(EstadoCita.Atendida, false)]    // terminal
    [InlineData(EstadoCita.Cancelada, false)]   // terminal
    [InlineData(EstadoCita.NoAsistio, false)]   // terminal
    public void PuedeRevisar_SegunEstado_SoloPendiente(string estado, bool esperado)
    {
        // Arrange
        var cita = Cita(estado, 3);

        // Act + Assert
        Assert.Equal(esperado, cita.PuedeRevisar);
    }

    // --- 2) Atender (Atendida / No asistió) ---
    [Theory]
    [InlineData(EstadoCita.Aprobada, 0, true)]     // aprobada y es hoy
    [InlineData(EstadoCita.Aprobada, -2, true)]    // aprobada y ya pasó
    [InlineData(EstadoCita.Aprobada, 1, false)]    // borde: es mañana (futura)
    [InlineData(EstadoCita.Pendiente, 0, false)]   // aún no se aprueba
    [InlineData(EstadoCita.Atendida, 0, false)]    // terminal
    [InlineData(EstadoCita.Rechazada, 0, false)]   // terminal
    public void PuedeAtender_EstadoYFecha_SoloAprobadaNoFutura(string estado, int dias, bool esperado)
    {
        // Arrange
        var cita = Cita(estado, dias);

        // Act + Assert
        Assert.Equal(esperado, cita.PuedeAtender);
    }

    // --- 3) Cancelar ---
    [Theory]
    [InlineData(EstadoCita.Pendiente, 5, true)]    // pendiente y futura
    [InlineData(EstadoCita.Aprobada, 1, true)]     // aprobada y es mañana
    [InlineData(EstadoCita.Aprobada, -1, false)]   // ya pasó
    [InlineData(EstadoCita.Atendida, 5, false)]    // terminal
    [InlineData(EstadoCita.Rechazada, 5, false)]   // terminal
    [InlineData(EstadoCita.Cancelada, 5, false)]   // ya cancelada
    public void PuedeCancelar_EstadoYFecha_SoloPendienteOAprobadaFutura(string estado, int dias, bool esperado)
    {
        // Arrange
        var cita = Cita(estado, dias);

        // Act + Assert
        Assert.Equal(esperado, cita.PuedeCancelar);
    }
}
