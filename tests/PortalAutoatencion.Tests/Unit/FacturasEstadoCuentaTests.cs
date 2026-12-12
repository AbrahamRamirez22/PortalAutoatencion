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
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Options;
using Moq;
using PortalAutoatencion.Tests.Infraestructura;
using PortalAutoatencion.Web.Models.Auditoria;
using PortalAutoatencion.Web.Services;
using PortalAutoatencion.Web.Services.Sql;
using QuestPDF.Infrastructure;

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

    // ============================================================
    // PU-44 · Consulta de facturas en BD (segregación, anuladas, moneda y estado)
    // ============================================================
    [Fact]
    public async Task FacturaService_ObtenerFacturasAsync_ExcluyeAnuladasAjenasYFiltraPorMonedaEstadoYNumero()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var ctx = fabrica.Contexto;
        var hoy = DateOnly.FromDateTime(DateTime.Today);

        var clienteA = SembradorDatosPruebas.CrearCliente(ctx, "Cliente Fact A", "20600000001");
        var clienteB = SembradorDatosPruebas.CrearCliente(ctx, "Cliente Fact B", "20600000002");
        var pen = SembradorDatosPruebas.CrearMoneda(ctx, "PEN", "Soles", "S/");
        var usd = SembradorDatosPruebas.CrearMoneda(ctx, "USD", "Dólares", "US$");

        // Factura 1 (Cliente A, PEN, Vencida)
        SembradorDatosPruebas.CrearFactura(ctx, clienteA.IdCliente, pen.IdMoneda,
            "F001", "00015001", hoy.AddDays(-40), hoy.AddDays(-10), total: 1180m, cobrado: 180m);
        // Factura 2 (Cliente A, PEN, Pagada)
        SembradorDatosPruebas.CrearFactura(ctx, clienteA.IdCliente, pen.IdMoneda,
            "F001", "00015002", hoy.AddDays(-20), hoy.AddDays(10), total: 590m, cobrado: 590m);
        // Factura 3 (Cliente A, USD, Pendiente)
        SembradorDatosPruebas.CrearFactura(ctx, clienteA.IdCliente, usd.IdMoneda,
            "F002", "00000800", hoy.AddDays(-5), hoy.AddDays(25), total: 1000m, cobrado: 0m);
        // Factura 4 (Cliente A, Anulada -> excluida)
        SembradorDatosPruebas.CrearFactura(ctx, clienteA.IdCliente, pen.IdMoneda,
            "F001", "00015003", hoy.AddDays(-15), hoy.AddDays(-2), total: 300m, cobrado: 0m, anulado: true);
        // Factura 5 (Cliente B, PEN -> excluida para Cliente A)
        SembradorDatosPruebas.CrearFactura(ctx, clienteB.IdCliente, pen.IdMoneda,
            "F001", "00015099", hoy.AddDays(-40), hoy.AddDays(-10), total: 900m, cobrado: 0m);

        var bitacoraMock = new Mock<IBitacoraService>();
        var servicio = new FacturaServiceSql(ctx, bitacoraMock.Object, Options.Create(new NubefactOptions()));

        // Act
        var todasA = await servicio.ObtenerFacturasAsync(clienteA.IdCliente);
        var vencidasSoles = await servicio.ObtenerFacturasAsync(clienteA.IdCliente, new FacturasFiltro
        {
            Moneda = "PEN",
            Estado = EstadoFactura.Vencida,
            Buscar = "f001-00015001"
        });

        // Assert
        Assert.Equal(3, todasA.Count); // excluye anulada y cliente B
        var unica = Assert.Single(vencidasSoles);
        Assert.Equal("F001-00015001", unica.NumeroComprobante);
        Assert.Equal(1000m, unica.Saldo);
        Assert.Equal(EstadoFactura.Vencida, unica.Estado);

        bitacoraMock.Verify(b => b.CrearBitacoraAsync(
            "Consultar Facturas", "Facturas", "Facturas", "",
            ResultadoBitacora.Exito, It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<string?>()), Times.Exactly(2));
    }

    // ============================================================
    // PU-45 · PDF de Nubefact (control de errores/segregación) y PDF de Estado de Cuenta
    // ============================================================
    [Fact]
    public async Task FacturaService_ObtenerPdfAsync_SinConfiguracionOConFacturaAjena_DevuelveNullYRegistraBitacora()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var ctx = fabrica.Contexto;

        var clienteA = SembradorDatosPruebas.CrearCliente(ctx, "Dueño PDF", "20600000011");
        var clienteB = SembradorDatosPruebas.CrearCliente(ctx, "Otro Cliente", "20600000012");
        var pen = SembradorDatosPruebas.CrearMoneda(ctx);
        var facturaA = SembradorDatosPruebas.CrearFactura(ctx, clienteA.IdCliente, pen.IdMoneda, "F001", "00020001");

        var bitacoraMock = new Mock<IBitacoraService>();
        var sinConfig = new FacturaServiceSql(ctx, bitacoraMock.Object, Options.Create(new NubefactOptions()));
        var conConfig = new FacturaServiceSql(ctx, bitacoraMock.Object, Options.Create(new NubefactOptions
        {
            Url = "http://127.0.0.1:9/api",
            Token = "token-demo"
        }));

        // Act
        var resSinConfig = await sinConfig.ObtenerPdfAsync(clienteA.IdCliente, facturaA.IdFacturado);
        var resAjena = await conConfig.ObtenerPdfAsync(clienteB.IdCliente, facturaA.IdFacturado);

        // Assert
        Assert.Null(resSinConfig);
        Assert.Null(resAjena);
        bitacoraMock.Verify(b => b.CrearBitacoraAsync(
            "Consultar Facturas", "Facturas", "Facturas", "",
            ResultadoBitacora.Fallido, It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<string?>()), Times.Exactly(2));
    }

    [Fact]
    public async Task FacturaService_ObtenerPdfAsync_RespuestaValidaYErrorDeRed_ManejaNubefactControladamente()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var ctx = fabrica.Contexto;

        var cliente = SembradorDatosPruebas.CrearCliente(ctx);
        var pen = SembradorDatosPruebas.CrearMoneda(ctx);
        var factura = SembradorDatosPruebas.CrearFactura(ctx, cliente.IdCliente, pen.IdMoneda, "F001", "00030001");

        // 1) Stub HTTP local que devuelve enlace PDF válido
        using var servidor = new TcpListener(IPAddress.Loopback, 0);
        servidor.Start();
        var puertoActivo = ((IPEndPoint)servidor.LocalEndpoint).Port;

        var tareaServidor = Task.Run(async () =>
        {
            using var conexion = await servidor.AcceptTcpClientAsync();
            using var flujo = conexion.GetStream();
            var buffer = new byte[4096];
            _ = await flujo.ReadAsync(buffer);

            const string cuerpo = """{"enlace_del_pdf":"https://nubefact.test/pdf/F001-00030001.pdf"}""";
            var bytesCuerpo = Encoding.UTF8.GetBytes(cuerpo);
            var cabecera = $"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: {bytesCuerpo.Length}\r\nConnection: close\r\n\r\n";

            await flujo.WriteAsync(Encoding.ASCII.GetBytes(cabecera));
            await flujo.WriteAsync(bytesCuerpo);
            await flujo.FlushAsync();
        });

        // 2) Puerto cerrado para forzar HttpRequestException sin salir a Internet
        int puertoCerrado;
        using (var temporal = new TcpListener(IPAddress.Loopback, 0))
        {
            temporal.Start();
            puertoCerrado = ((IPEndPoint)temporal.LocalEndpoint).Port;
        }

        var bitacoraMock = new Mock<IBitacoraService>();
        var servicioOk = new FacturaServiceSql(ctx, bitacoraMock.Object, Options.Create(new NubefactOptions
        {
            Url = $"http://127.0.0.1:{puertoActivo}/api",
            Token = "token-valido"
        }));
        var servicioCaido = new FacturaServiceSql(ctx, bitacoraMock.Object, Options.Create(new NubefactOptions
        {
            Url = $"http://127.0.0.1:{puertoCerrado}/api",
            Token = "token-valido"
        }));

        // Act
        var enlace = await servicioOk.ObtenerPdfAsync(cliente.IdCliente, factura.IdFacturado);
        await tareaServidor;
        var falloRed = await servicioCaido.ObtenerPdfAsync(cliente.IdCliente, factura.IdFacturado);

        // Assert
        Assert.Equal("https://nubefact.test/pdf/F001-00030001.pdf", enlace);
        Assert.Null(falloRed);

        bitacoraMock.Verify(b => b.CrearBitacoraAsync(
            "Consultar Facturas", "Facturas", "Facturas", factura.IdFacturado.ToString(),
            ResultadoBitacora.Exito, It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<string?>()), Times.Once);
        bitacoraMock.Verify(b => b.CrearBitacoraAsync(
            "Consultar Facturas", "Facturas", "Facturas", factura.IdFacturado.ToString(),
            ResultadoBitacora.Fallido, It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<string?>()), Times.Once);
    }

    [Fact]
    public void FacturaService_GenerarEstadoCuentaPdf_ConComprobantesYVacio_GeneraPdfValido()
    {
        // Arrange
        QuestPDF.Settings.License = LicenseType.Community;
        using var fabrica = new FabricaDbContextPruebas();
        var servicio = new FacturaServiceSql(
            fabrica.Contexto,
            Mock.Of<IBitacoraService>(),
            Options.Create(new NubefactOptions()));

        var modeloConDatos = new EstadoCuentaViewModel
        {
            NombreCliente = "Cliente Demo S.A.C.",
            Moneda = "PEN",
            FechaCorte = DateTime.Today,
            TotalFacturado = 1000m,
            TotalCobrado = 400m,
            PorVencer = 300m,
            Vencido1a30 = 300m,
            Comprobantes =
            [
                new FacturaItem
                {
                    SerieDoc = "F001",
                    NumDoc = "00001234",
                    Moneda = "PEN",
                    FechaEmision = DateTime.Today.AddDays(-20),
                    FechaVencimiento = DateTime.Today.AddDays(-5),
                    Total = 1000m,
                    Cobrado = 400m,
                    Saldo = 600m
                }
            ]
        };

        var modeloVacio = new EstadoCuentaViewModel
        {
            NombreCliente = "Cliente Sin Deuda S.A.C.",
            Moneda = "USD",
            FechaCorte = DateTime.Today
        };

        // Act
        var pdfConDatos = servicio.GenerarEstadoCuentaPdf(modeloConDatos);
        var pdfVacio = servicio.GenerarEstadoCuentaPdf(modeloVacio);

        // Assert: firma estándar de archivo PDF (%PDF-)
        Assert.True(pdfConDatos.Length > 500);
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdfConDatos, 0, 5));
        Assert.True(pdfVacio.Length > 500);
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdfVacio, 0, 5));
    }
}
