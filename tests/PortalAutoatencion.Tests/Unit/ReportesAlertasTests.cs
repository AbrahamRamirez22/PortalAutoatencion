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
using PortalAutoatencion.Web.Models.Alertas;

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

    // ============================================================
    // PU-12 · Resumen del PCR en la pantalla de reportes
    // Trazabilidad: OE1 / indicador PCR (meta 100 %)
    // Prueba ReportesViewModel: solo cuenta envíos de los últimos
    // 30 días, calcula el % en plazo y los envíos con problema.
    // También ReporteItem.Correos (destinatarios separados por ;).
    // ============================================================
    private static EjecucionItem Envio(int diasAtras, int minutosTarde, string estado = EstadoEjecucion.Enviado)
    {
        var limite = DateTime.Now.AddDays(-diasAtras);
        return new EjecucionItem { FechaLimite = limite, FechaEnvio = limite.AddMinutes(minutosTarde), Estado = estado };
    }

    [Fact]
    public void Resumen_EnviosDelMes_CalculaPorcentajeEnPlazo()
    {
        // Arrange: 4 envíos recientes (3 en plazo, 1 tarde) + 1 de hace 60 días (no cuenta)
        var modelo = new ReportesViewModel
        {
            Reportes =
            [
                new ReporteItem { Activo = true,  Ejecuciones = [Envio(2, -10), Envio(9, 0)] },
                new ReporteItem { Activo = true,  Ejecuciones = [Envio(5, -30), Envio(12, 45)] },
                new ReporteItem { Activo = false, Ejecuciones = [Envio(60, 90)] },
            ]
        };

        // Act + Assert
        Assert.Equal(2, modelo.Activos);
        Assert.Equal(4, modelo.EnviosRecientes.Count);     // el de hace 60 días queda fuera
        Assert.Equal(3, modelo.EnviadosEnPlazo);
        Assert.Equal(1, modelo.ConProblema);
        Assert.Equal(75, modelo.PorcentajeEnPlazo);        // 3 de 4
    }

    [Fact]
    public void Resumen_SinEnvios_PorcentajeCeroSinError()
    {
        // Arrange: sin envíos (denominador cero)
        var modelo = new ReportesViewModel();

        // Act + Assert
        Assert.Equal(0, modelo.PorcentajeEnPlazo);
    }

    [Theory]
    [InlineData("a@cliente.pe", 1)]
    [InlineData("a@cliente.pe;b@cliente.pe", 2)]
    [InlineData(" a@cliente.pe ; b@cliente.pe ; ", 2)]   // espacios y ; sobrante
    [InlineData("", 0)]
    public void Correos_ListaSeparadaPorPuntoYComa_SeparaDestinatarios(string correos, int esperado)
    {
        // Arrange
        var reporte = new ReporteItem { CorreosDestinatarios = correos };

        // Act + Assert
        Assert.Equal(esperado, reporte.Correos.Length);
        Assert.All(reporte.Correos, c => Assert.Equal(c.Trim(), c));
    }

    // ============================================================
    // PU-14 · Reglas de alerta aduanera activas
    // Trazabilidad: OE3 / indicador PCA · motor de alertas
    //               (ignora reglas desactivadas)
    // Prueba ReglaAlertaViewModel.DiasActivos: solo toma las reglas
    // activas y las ordena de mayor a menor anticipación (30, 15, 7).
    // ============================================================
    [Fact]
    public void DiasActivos_ReglasMixtas_SoloActivasDeMayorAMenor()
    {
        // Arrange: reglas de 7, 30, 15 y 60 días; la de 60 está desactivada
        var modelo = new ReglaAlertaViewModel
        {
            Reglas =
            [
                new ReglaAlertaItem { DiasAnticipacion = 7,  Activo = true },
                new ReglaAlertaItem { DiasAnticipacion = 30, Activo = true },
                new ReglaAlertaItem { DiasAnticipacion = 60, Activo = false },
                new ReglaAlertaItem { DiasAnticipacion = 15, Activo = true },
            ]
        };

        // Act
        var dias = modelo.DiasActivos;

        // Assert
        Assert.Equal(new[] { 30, 15, 7 }, dias);
    }

    [Fact]
    public void DiasActivos_TodasDesactivadas_ListaVacia()
    {
        // Arrange
        var modelo = new ReglaAlertaViewModel
        {
            Reglas = [new ReglaAlertaItem { DiasAnticipacion = 30, Activo = false }]
        };

        // Act + Assert
        Assert.Empty(modelo.DiasActivos);
    }

    // ============================================================
    // PU-21 · Programación de un reporte y su último envío
    // Trazabilidad: OE1 / PCR · Módulo 3.8 Reportes programados
    // Prueba ReporteItem.Programacion (texto "Mensual · día 5 · 08:00"
    // o "Semanal · lunes · 08:00") y UltimaEjecucion.
    // ============================================================
    [Theory]
    [InlineData(FrecuenciaReporte.Mensual, 5, 8, "Mensual · día 5 · 08:00")]
    [InlineData(FrecuenciaReporte.Mensual, 28, 17, "Mensual · día 28 · 17:00")]
    [InlineData(FrecuenciaReporte.Semanal, 1, 8, "Semanal · lunes · 08:00")]
    [InlineData(FrecuenciaReporte.Semanal, 5, 9, "Semanal · viernes · 09:00")]
    public void Programacion_FrecuenciaDiaYHora_ArmaTexto(string frecuencia, int dia, int hora, string esperado)
    {
        // Arrange
        var reporte = new ReporteItem
        {
            Frecuencia = frecuencia,
            DiaEjecucion = dia,
            HoraEjecucion = new TimeSpan(hora, 0, 0)
        };

        // Act + Assert
        Assert.Equal(esperado, reporte.Programacion);
    }

    [Fact]
    public void UltimaEjecucion_ConYSinEnvios_DevuelveLaMasReciente()
    {
        // Arrange: las ejecuciones vienen de la más reciente a la más antigua
        var reciente = new EjecucionItem { Estado = EstadoEjecucion.Enviado };
        var conEnvios = new ReporteItem { Ejecuciones = [reciente, new EjecucionItem { Estado = EstadoEjecucion.Fallido }] };
        var sinEnvios = new ReporteItem();

        // Act + Assert
        Assert.Same(reciente, conEnvios.UltimaEjecucion);
        Assert.Null(sinEnvios.UltimaEjecucion);   // reporte nuevo: sin error
    }
}
