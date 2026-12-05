// ============================================================
// FacturasEstadoCuentaTests
// PU-06 · Estado de factura y antigüedad del saldo
// Trazabilidad: CU05 Consultar facturas · CU08 Estado de cuenta
//               (RN05 saldo = total - cobrado, RN07–RN08 antigüedad)
// Prueba:
//  1) FacturaItem.Estado: Pagada / Pendiente / Vencida.
//  2) EstadoCuentaViewModel.DiasVencida: días de atraso.
//  3) EstadoCuentaViewModel.SaldoPendiente y Porcentaje de cada tramo.
// ============================================================

using PortalAutoatencion.Web.Models.Facturas;

namespace PortalAutoatencion.Tests.Unit;

public class FacturasEstadoCuentaTests
{
    // Factura con saldo que vence a "dias" de hoy (negativo = ya venció)
    private static FacturaItem Factura(decimal saldo, int dias) => new()
    {
        Total = 1000m,
        Cobrado = 1000m - saldo,
        Saldo = saldo,
        FechaEmision = DateTime.Today.AddDays(-60),
        FechaVencimiento = DateTime.Today.AddDays(dias)
    };

    // --- 1) Estado de la factura ---
    [Theory]
    [InlineData(0, -10, EstadoFactura.Pagada)]       // sin saldo: pagada aunque haya vencido
    [InlineData(0, 10, EstadoFactura.Pagada)]
    [InlineData(500, 10, EstadoFactura.Pendiente)]   // con saldo y aún no vence
    [InlineData(500, 0, EstadoFactura.Pendiente)]    // borde: vence hoy
    [InlineData(500, -1, EstadoFactura.Vencida)]     // borde: venció ayer
    [InlineData(500, -45, EstadoFactura.Vencida)]
    public void Estado_SaldoYVencimiento_DevuelveEstadoCorrecto(int saldo, int dias, string esperado)
    {
        // Arrange
        var factura = Factura(saldo, dias);

        // Act + Assert
        Assert.Equal(esperado, factura.Estado);
    }

    // --- 2) Días de atraso ---
    [Theory]
    [InlineData(500, 10, 0)]     // aún no vence
    [InlineData(500, 0, 0)]      // borde: vence hoy
    [InlineData(500, -1, 1)]     // borde: 1 día de atraso
    [InlineData(500, -31, 31)]   // cae en el tramo 31–60
    [InlineData(0, -31, 0)]      // pagada: no tiene atraso
    public void DiasVencida_SaldoYVencimiento_CuentaDiasDeAtraso(int saldo, int dias, int esperado)
    {
        // Arrange
        var factura = Factura(saldo, dias);

        // Act
        var atraso = EstadoCuentaViewModel.DiasVencida(factura);

        // Assert
        Assert.Equal(esperado, atraso);
    }

    // --- 3) Saldo pendiente y porcentaje de cada tramo ---
    [Fact]
    public void SaldoPendiente_YPorcentajes_CuadranConLosTramos()
    {
        // Arrange: facturado 10 000, cobrado 6 000 → debe 4 000
        var cuenta = new EstadoCuentaViewModel
        {
            TotalFacturado = 10000m,
            TotalCobrado = 6000m,
            PorVencer = 2000m,
            Vencido1a30 = 1000m,
            Vencido31a60 = 600m,
            VencidoMas60 = 400m
        };

        // Act
        var saldo = cuenta.SaldoPendiente;
        var sumaTramos = cuenta.PorVencer + cuenta.Vencido1a30 + cuenta.Vencido31a60 + cuenta.VencidoMas60;

        // Assert
        Assert.Equal(4000m, saldo);
        Assert.Equal(saldo, sumaTramos);                       // los 4 tramos suman el saldo
        Assert.Equal(50, cuenta.Porcentaje(cuenta.PorVencer));  // 2000 de 4000
        Assert.Equal(25, cuenta.Porcentaje(cuenta.Vencido1a30));
        Assert.Equal(15, cuenta.Porcentaje(cuenta.Vencido31a60));
        Assert.Equal(10, cuenta.Porcentaje(cuenta.VencidoMas60));
    }

    [Fact]
    public void Porcentaje_SinSaldoPendiente_DevuelveCeroSinError()
    {
        // Arrange: todo cobrado (denominador cero)
        var cuenta = new EstadoCuentaViewModel { TotalFacturado = 5000m, TotalCobrado = 5000m };

        // Act
        var porcentaje = cuenta.Porcentaje(0m);

        // Assert
        Assert.Equal(0, porcentaje);
    }

    // ============================================================
    // PU-17 · Moneda de facturas y estado de cuenta
    // Trazabilidad: CU05 RN04 · CU08 RN04 (no mezclar soles con
    //               dólares; el estado de cuenta carga en soles)
    // Prueba ConMoneda (símbolo S/ o US$), el número de comprobante
    // y que el estado de cuenta empiece en PEN.
    // ============================================================
    [Theory]
    [InlineData("PEN", 4956, "S/ 4,956.00")]
    [InlineData("USD", 1624.5, "US$ 1,624.50")]
    [InlineData("PEN", 0, "S/ 0.00")]
    public void ConMoneda_SegunMoneda_PoneSimboloCorrecto(string moneda, double monto, string esperado)
    {
        // Arrange: formato en-US para que el separador sea fijo en cualquier PC
        var cultura = System.Globalization.CultureInfo.CurrentCulture;
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("en-US");
        try
        {
            var factura = new FacturaItem { Moneda = moneda };
            var cuenta = new EstadoCuentaViewModel { Moneda = moneda };

            // Act + Assert: la factura y el estado de cuenta muestran lo mismo
            Assert.Equal(esperado, factura.ConMoneda((decimal)monto));
            Assert.Equal(esperado, cuenta.ConMoneda((decimal)monto));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = cultura;
        }
    }

    [Fact]
    public void EstadoCuenta_PorDefecto_CargaEnSoles()
    {
        // Act + Assert
        Assert.Equal("PEN", new EstadoCuentaViewModel().Moneda);
    }

    [Fact]
    public void NumeroComprobante_SerieYNumero_SeUnenConGuion()
    {
        // Arrange
        var factura = new FacturaItem { SerieDoc = "F001", NumDoc = "00015890" };

        // Act + Assert
        Assert.Equal("F001-00015890", factura.NumeroComprobante);
    }
}
