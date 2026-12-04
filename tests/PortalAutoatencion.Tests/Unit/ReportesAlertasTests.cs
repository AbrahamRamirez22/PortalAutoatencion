// ============================================================
// ReportesAlertasTests
// PU-08 · Cumplimiento de plazo de un reporte programado
// Trazabilidad: OE1 / indicador PCR (reportes enviados en plazo)
// Prueba EjecucionItem.PlazoCumplido (igual que la columna
// IsPlazoCumplido de la BD):
//  - Enviado hasta la fecha límite   → true
//  - Enviado después del límite       → false
//  - No enviado y el límite ya pasó   → false
//  - No enviado y aún no llega el límite → null (todavía no se mide)
// ============================================================

using PortalAutoatencion.Web.Models.Reportes;

namespace PortalAutoatencion.Tests.Unit;

public class ReportesAlertasTests
{
    // minutosEnvio: minutos respecto al límite (negativo = antes); null = no se envió
    // horasLimite:  horas desde ahora hasta el límite (negativo = ya pasó)
    [Theory]
    [InlineData(-30, -2, true)]    // enviado 30 min antes del límite
    [InlineData(0, -2, true)]      // borde: enviado justo en el límite
    [InlineData(1, -2, false)]     // borde: 1 minuto tarde
    [InlineData(120, -5, false)]   // 2 horas tarde
    [InlineData(null, -1, false)]  // no se envió y el límite ya pasó
    [InlineData(null, 3, null)]    // no se envió y aún hay tiempo
    public void PlazoCumplido_EnvioYLimite_DevuelveCumplimiento(int? minutosEnvio, int horasLimite, bool? esperado)
    {
        // Arrange
        var limite = DateTime.Now.AddHours(horasLimite);
        var ejecucion = new EjecucionItem
        {
            FechaLimite = limite,
            FechaEnvio = minutosEnvio is null ? null : limite.AddMinutes(minutosEnvio.Value)
        };

        // Act
        var cumplido = ejecucion.PlazoCumplido;

        // Assert
        Assert.Equal(esperado, cumplido);
    }
}
