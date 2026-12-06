// ============================================================
// MovimientosConsultaTests
// PU-07 · Estado de un despacho (autorización de retiro)
// Trazabilidad: CU04 Consultar despachos · RN01–RN02
// Prueba AutorizacionRetiroItem.Estado:
//  - Sin constancia de salida        → Pendiente de retiro
//  - Entregó menos de lo autorizado  → Entrega parcial
//  - Entregó todo lo autorizado      → Entregado
// ============================================================

using PortalAutoatencion.Web.Models.Despachos;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Ingresos;

namespace PortalAutoatencion.Tests.Unit;

public class MovimientosConsultaTests
{
    [Theory]
    [InlineData(false, 100, 0, EstadoDespacho.Pendiente)]    // aún sin constancia
    [InlineData(false, 100, 100, EstadoDespacho.Pendiente)]  // sin constancia manda, aunque haya cifra
    [InlineData(true, 100, 60, EstadoDespacho.Parcial)]      // faltan 40 bultos
    [InlineData(true, 100, 99, EstadoDespacho.Parcial)]      // borde: falta 1 bulto
    [InlineData(true, 100, 100, EstadoDespacho.Entregado)]   // borde: entregó exacto
    [InlineData(true, 100, 105, EstadoDespacho.Entregado)]   // entregó de más
    public void Estado_ConstanciaYBultos_DevuelveEstadoCorrecto(
        bool tieneConstancia, int autorizados, int entregados, string esperado)
    {
        // Arrange
        var despacho = new AutorizacionRetiroItem
        {
            TieneConstancia = tieneConstancia,
            TotalBultos = autorizados,
            TotalEntregados = entregados
        };

        // Act
        var estado = despacho.Estado;

        // Assert
        Assert.Equal(esperado, estado);
    }

    // ============================================================
    // PU-10 · Plazo aduanero de una orden de ingreso
    // Trazabilidad: CU03 Consultar ingresos · RN01–RN02
    // Prueba OrdenIngresoItem: una orden nacionalizada no tiene plazo
    // (el vencimiento no aplica) y una aduanera toma su estado.
    // ============================================================
    [Theory]
    [InlineData(null, null, EstadoAduanero.Nacionalizado)]   // nacionalizada: no aplica
    [InlineData(45, 45, EstadoAduanero.EnPlazo)]
    [InlineData(30, 30, EstadoAduanero.PorVencer)]           // borde de la alerta
    [InlineData(0, 0, EstadoAduanero.PorVencer)]             // vence hoy
    [InlineData(-5, -5, EstadoAduanero.Vencido)]
    public void OrdenIngreso_FechaVencimiento_CalculaDiasYEstado(int? diasVencimiento, int? diasEsperados, string estadoEsperado)
    {
        // Arrange
        var orden = new OrdenIngresoItem
        {
            EsAduanero = diasVencimiento is not null,
            FechaVencimientoRegimen = diasVencimiento is null ? null : DateTime.Today.AddDays(diasVencimiento.Value)
        };

        // Act + Assert
        Assert.Equal(diasEsperados, orden.DiasRestantes);
        Assert.Equal(estadoEsperado, orden.Estado);
    }

    // ============================================================
    // PU-22 · Totales de ingresos y despachos, y guía de remisión
    // Trazabilidad: CU03 Consultar ingresos · CU04 Consultar despachos
    // Prueba los totales del resumen (órdenes y bultos) y cómo se
    // muestra la guía de remisión (serie-número o "—" si no hay).
    // ============================================================
    [Fact]
    public void Totales_IngresosYDespachos_SumanOrdenesYBultos()
    {
        // Arrange
        var ingresos = new IngresosViewModel
        {
            Items = [new OrdenIngresoItem { TotalBultos = 120 }, new OrdenIngresoItem { TotalBultos = 80.5m }]
        };
        var despachos = new DespachosViewModel
        {
            Items =
            [
                new AutorizacionRetiroItem { TotalBultos = 50 },
                new AutorizacionRetiroItem { TotalBultos = 30 },
                new AutorizacionRetiroItem { TotalBultos = 20 },
            ]
        };

        // Act + Assert
        Assert.Equal(2, ingresos.TotalOrdenes);
        Assert.Equal(200.5m, ingresos.TotalBultos);
        Assert.Equal(3, despachos.TotalDespachos);
        Assert.Equal(100m, despachos.TotalBultos);
    }

    [Fact]
    public void Totales_SinMovimientos_TodoEnCero()
    {
        // Act + Assert
        Assert.Equal(0, new IngresosViewModel().TotalOrdenes);
        Assert.Equal(0m, new DespachosViewModel().TotalBultos);
    }

    [Theory]
    [InlineData("T001", "00045", "T001-00045")]
    [InlineData(null, null, "—")]   // aún sin guía
    public void GuiaRemision_SerieYNumero_SeMuestraCorrecta(string? serie, string? numero, string esperado)
    {
        // Arrange
        var linea = new DetalleRetiroItem { SerieGuia = serie, NumeroGuia = numero };

        // Act + Assert
        Assert.Equal(esperado, linea.GuiaRemision);
    }
}
