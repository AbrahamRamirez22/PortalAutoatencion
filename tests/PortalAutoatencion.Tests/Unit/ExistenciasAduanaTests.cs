// ============================================================
// ExistenciasAduanaTests
// PU-01 · Clasificación de permanencia aduanera
// Trazabilidad: CU01 RN02–RN03 · OE3 (control de plazos aduaneros)
// Prueba la regla EstadoAduanero.SegunDias: según los días que
// faltan para el vencimiento, el lote queda Vencido, Por Vencer
// o En Plazo (umbral de alerta: 30 días).
// ============================================================

using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Existencias;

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

    // ============================================================
    // PU-09 · Agrupación de existencias por orden de ingreso
    // Trazabilidad: CU01 Consultar existencias · RN01 (saldo por lote)
    //               · RN02 (estado de la orden) · RN03 (más urgentes primero)
    // Prueba OrdenExistencia.Agrupar: junta los lotes de cada orden,
    // suma su saldo, calcula el estado y ordena por urgencia
    // (vencidas primero, nacionalizadas al final).
    // ============================================================
    [Fact]
    public void Agrupar_LotesDeVariasOrdenes_AgrupaSumaYOrdenaPorUrgencia()
    {
        // Arrange: orden 1 vence en 10 días (2 lotes), orden 2 nacionalizada,
        //          orden 3 venció hace 2 días
        var hoy = DateTime.Today;
        var lotes = new List<ExistenciaItem>
        {
            new() { IdOrdenIngreso = 1, NumeroOrdenIngreso = "OI-001", Producto = "Arroz",  SaldoBultos = 5, EsAduanero = true,  FechaVencimientoRegimen = hoy.AddDays(10), FechaIngreso = hoy.AddDays(-80) },
            new() { IdOrdenIngreso = 1, NumeroOrdenIngreso = "OI-001", Producto = "Azúcar", SaldoBultos = 7, EsAduanero = true,  FechaVencimientoRegimen = hoy.AddDays(10), FechaIngreso = hoy.AddDays(-80) },
            new() { IdOrdenIngreso = 2, NumeroOrdenIngreso = "OI-002", Producto = "Harina", SaldoBultos = 3, EsAduanero = false, FechaVencimientoRegimen = null,            FechaIngreso = hoy.AddDays(-20) },
            new() { IdOrdenIngreso = 3, NumeroOrdenIngreso = "OI-003", Producto = "Aceite", SaldoBultos = 4, EsAduanero = true,  FechaVencimientoRegimen = hoy.AddDays(-2), FechaIngreso = hoy.AddDays(-100) },
        };

        // Act
        var ordenes = OrdenExistencia.Agrupar(lotes);

        // Assert: 3 órdenes, en orden de urgencia
        Assert.Equal(3, ordenes.Count);
        Assert.Equal(new[] { "OI-003", "OI-001", "OI-002" }, ordenes.Select(o => o.NumeroOrdenIngreso));

        // La orden 1 junta sus 2 lotes y suma su saldo
        var orden1 = ordenes.Single(o => o.IdOrdenIngreso == 1);
        Assert.Equal(2, orden1.Productos.Count);
        Assert.Equal(12m, orden1.SaldoTotal);

        // Estado de cada orden
        Assert.Equal(EstadoAduanero.Vencido, ordenes[0].Estado);
        Assert.Equal(EstadoAduanero.PorVencer, ordenes[1].Estado);
        Assert.Equal(EstadoAduanero.Nacionalizado, ordenes[2].Estado);
    }
}
