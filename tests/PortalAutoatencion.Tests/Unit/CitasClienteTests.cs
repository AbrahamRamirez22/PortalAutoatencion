// ============================================================
// CitasClienteTests
// PU-03 · Normalización y formato de placa
// Trazabilidad: CU06 Solicitar cita · RN04 (placa)
// Prueba dos reglas de NuevaCitaViewModel:
//  1) PlacaNormalizada(): pasa a mayúsculas y agrega el guion
//     (abc123 → ABC-123).
//  2) El formato de placa: solo se acepta ABC-123 (con o sin guion).
// ============================================================

using System.ComponentModel.DataAnnotations;
using PortalAutoatencion.Web.Models.Citas;

namespace PortalAutoatencion.Tests.Unit;

public class CitasClienteTests
{
    // --- 1) Normalización ---
    [Theory]
    [InlineData("abc123", "ABC-123")]      // minúsculas y sin guion
    [InlineData("ABC123", "ABC-123")]      // sin guion
    [InlineData("abc-123", "ABC-123")]     // minúsculas con guion
    [InlineData("ABC-123", "ABC-123")]     // ya viene bien
    [InlineData("  a1b-2c3 ", "A1B-2C3")]  // con espacios alrededor
    public void PlacaNormalizada_PlacaIngresada_DevuelveMayusculasConGuion(string ingresada, string esperada)
    {
        // Arrange
        var modelo = new NuevaCitaViewModel { PlacaVehiculo = ingresada };

        // Act
        var placa = modelo.PlacaNormalizada();

        // Assert
        Assert.Equal(esperada, placa);
    }

    // --- 2) Formato permitido ---
    [Theory]
    [InlineData("ABC-123", true)]     // formato oficial
    [InlineData("abc123", true)]      // sin guion: se acepta y luego se normaliza
    [InlineData("AB-1234", false)]    // grupos de 2 y 4
    [InlineData("ABCD-123", false)]   // demasiado larga
    [InlineData("AB-12", false)]      // demasiado corta
    [InlineData("ABC 123", false)]    // espacio en vez de guion
    [InlineData("", false)]           // vacía (obligatoria)
    public void PlacaVehiculo_Formato_SeValidaComoABC123(string placa, bool esperadoValido)
    {
        // Arrange
        var modelo = new NuevaCitaViewModel { PlacaVehiculo = placa };
        var errores = new List<ValidationResult>();
        var contexto = new ValidationContext(modelo) { MemberName = nameof(NuevaCitaViewModel.PlacaVehiculo) };

        // Act: se valida solo el campo placa
        var esValido = Validator.TryValidateProperty(modelo.PlacaVehiculo, contexto, errores);

        // Assert
        Assert.Equal(esperadoValido, esValido);
    }

    // ============================================================
    // PU-05 · Cálculo de cupos de una franja
    // Trazabilidad: CU06 Solicitar cita · RN03 (cupos)
    // ============================================================

    // --- 1) Qué estados ocupan cupo ---
    [Theory]
    [InlineData(EstadoCita.Pendiente, true)]
    [InlineData(EstadoCita.Aprobada, true)]
    [InlineData(EstadoCita.Atendida, true)]
    [InlineData(EstadoCita.Rechazada, false)]   // libera el cupo
    [InlineData(EstadoCita.Cancelada, false)]   // libera el cupo
    [InlineData(EstadoCita.NoAsistio, false)]
    public void OcupanCupo_SegunEstado_SoloPendienteAprobadaYAtendida(string estado, bool esperadoOcupa)
    {
        // Act
        var ocupa = EstadoCita.OcupanCupo.Contains(estado);

        // Assert
        Assert.Equal(esperadoOcupa, ocupa);
    }

    // --- 2) Cupos disponibles y si la franja se puede elegir ---
    [Theory]
    [InlineData(5, 2, false, 3, true)]    // quedan 3 cupos
    [InlineData(5, 4, false, 1, true)]    // borde: queda el último cupo
    [InlineData(5, 5, false, 0, false)]   // borde: franja llena
    [InlineData(5, 7, false, 0, false)]   // sobreocupada: nunca negativo
    [InlineData(0, 0, false, 0, false)]   // excepción con cierre (capacidad 0)
    [InlineData(5, 0, true, 5, false)]    // hay cupos, pero la franja ya empezó
    public void FranjaDisponible_CapacidadYOcupados_CalculaCupos(
        int capacidad, int ocupados, bool yaPaso, int esperadoDisponibles, bool esperadoSePuedeElegir)
    {
        // Arrange
        var franja = new FranjaDisponible { Capacidad = capacidad, Ocupados = ocupados, YaPaso = yaPaso };

        // Act
        var disponibles = franja.Disponibles;
        var sePuedeElegir = franja.SePuedeElegir;

        // Assert
        Assert.Equal(esperadoDisponibles, disponibles);
        Assert.Equal(esperadoSePuedeElegir, sePuedeElegir);
    }
}
