// ============================================================
// ExistenciasAduanaTests
// PU-01 · Clasificación de permanencia aduanera
// Trazabilidad: CU01 RN02–RN03 · OE3 (control de plazos aduaneros)
// Prueba la regla EstadoAduanero.SegunDias: según los días que
// faltan para el vencimiento, el lote queda Vencido, Por Vencer
// o En Plazo (umbral de alerta: 30 días).
// ============================================================

using PortalAutoatencion.Web.Models;

namespace PortalAutoatencion.Tests.Unit;

public class ExistenciasAduanaTests
{
    [Theory]
    [InlineData(-10, EstadoAduanero.Vencido)]    // venció hace 10 días
    [InlineData(-1, EstadoAduanero.Vencido)]     // borde: venció ayer
    [InlineData(0, EstadoAduanero.PorVencer)]    // borde: vence hoy
    [InlineData(15, EstadoAduanero.PorVencer)]   // dentro de la alerta
    [InlineData(30, EstadoAduanero.PorVencer)]   // borde: último día de alerta
    [InlineData(31, EstadoAduanero.EnPlazo)]     // borde: primer día en plazo
    [InlineData(120, EstadoAduanero.EnPlazo)]    // lejos del vencimiento
    public void SegunDias_DiasRestantes_DevuelveEstadoCorrecto(int diasRestantes, string estadoEsperado)
    {
        // Arrange: los días restantes vienen de [InlineData]

        // Act
        var estado = EstadoAduanero.SegunDias(diasRestantes);

        // Assert
        Assert.Equal(estadoEsperado, estado);
    }
}
