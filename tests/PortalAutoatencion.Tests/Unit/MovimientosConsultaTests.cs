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
using Moq;
using PortalAutoatencion.Tests.Infraestructura;
using PortalAutoatencion.Web.Models.Auditoria;
using PortalAutoatencion.Web.Services;
using PortalAutoatencion.Web.Services.Sql;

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

    // ============================================================
    // PU-42 · Consulta de ingresos en BD (filtros, segregación y detalle)
    // ============================================================
    [Fact]
    public async Task IngresoService_ObtenerOrdenesAsync_FiltraPorTipoFechaTextoYSegregaCliente()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var ctx = fabrica.Contexto;

        var clienteA = SembradorDatosPruebas.CrearCliente(ctx, "Cliente A S.A.C.", "20500000001");
        var clienteB = SembradorDatosPruebas.CrearCliente(ctx, "Cliente B S.A.C.", "20500000002");
        var unidad = SembradorDatosPruebas.CrearUnidadBulto(ctx);
        var prodA = SembradorDatosPruebas.CrearProducto(ctx, clienteA.IdCliente, unidad.IdUnidadBulto, "COD-RESINA", "Resina Industrial");
        var prodB = SembradorDatosPruebas.CrearProducto(ctx, clienteB.IdCliente, unidad.IdUnidadBulto, "COD-RESINA", "Resina Industrial");

        // Orden 1 (Cliente A): Aduanera dentro de rango y coincide con búsqueda
        var oi1 = SembradorDatosPruebas.CrearOrdenIngreso(ctx, clienteA.IdCliente, unidad.IdUnidadBulto,
            "OI-ING-01", esAduanero: true,
            fechaVencimientoRegimen: new DateOnly(2026, 12, 20),
            fechaIngreso: new DateTime(2026, 11, 10, 9, 0, 0));
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oi1.IdOrdenIngreso, prodA.IdProducto, unidad.IdUnidadBulto, 80m, "LOTE-X1");

        // Orden 2 (Cliente A): Nacionalizada en mismo mes
        var oi2 = SembradorDatosPruebas.CrearOrdenIngreso(ctx, clienteA.IdCliente, unidad.IdUnidadBulto,
            "OI-ING-02", esAduanero: false,
            fechaIngreso: new DateTime(2026, 11, 12, 10, 0, 0));
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oi2.IdOrdenIngreso, prodA.IdProducto, unidad.IdUnidadBulto, 40m, "LOTE-X2");

        // Orden 3 (Cliente B): Aduanera igual pero de otro cliente (no debe aparecer para Cliente A)
        var oiAjena = SembradorDatosPruebas.CrearOrdenIngreso(ctx, clienteB.IdCliente, unidad.IdUnidadBulto,
            "OI-ING-99", esAduanero: true,
            fechaVencimientoRegimen: new DateOnly(2026, 12, 20),
            fechaIngreso: new DateTime(2026, 11, 10, 9, 0, 0));
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oiAjena.IdOrdenIngreso, prodB.IdProducto, unidad.IdUnidadBulto, 50m, "LOTE-X1");

        var bitacoraMock = new Mock<IBitacoraService>();
        var servicio = new IngresoServiceSql(ctx, bitacoraMock.Object);

        // Act
        var resultado = await servicio.ObtenerOrdenesAsync(clienteA.IdCliente, new IngresosFiltro
        {
            Desde = new DateTime(2026, 11, 1),
            Hasta = new DateTime(2026, 11, 30),
            Tipo = "Aduanero",
            Buscar = "LOTE-X1"
        });

        // Assert
        var unica = Assert.Single(resultado);
        Assert.Equal("OI-ING-01", unica.Correlativo);
        Assert.Equal(80m, unica.TotalBultos);
        Assert.True(unica.EsAduanero);

        bitacoraMock.Verify(b => b.CrearBitacoraAsync(
            "Consultar Ingreso", "Ingresos", "OrdenIngreso", "",
            ResultadoBitacora.Exito, It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<string?>()), Times.Once);
    }

    [Fact]
    public async Task IngresoService_ObtenerDetalleAsync_ValidaPropiedadDelClienteYRegistraBitacora()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var ctx = fabrica.Contexto;

        var clienteA = SembradorDatosPruebas.CrearCliente(ctx, "Cliente A", "20500000011");
        var clienteB = SembradorDatosPruebas.CrearCliente(ctx, "Cliente B", "20500000012");
        var unidad = SembradorDatosPruebas.CrearUnidadBulto(ctx);
        var prodA = SembradorDatosPruebas.CrearProducto(ctx, clienteA.IdCliente, unidad.IdUnidadBulto);
        var oi = SembradorDatosPruebas.CrearOrdenIngreso(ctx, clienteA.IdCliente, unidad.IdUnidadBulto, "OI-DET-01");
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oi.IdOrdenIngreso, prodA.IdProducto, unidad.IdUnidadBulto, 35m, "LOTE-DET");

        var bitacoraMock = new Mock<IBitacoraService>();
        var servicio = new IngresoServiceSql(ctx, bitacoraMock.Object);

        // Act
        var propio = await servicio.ObtenerDetalleAsync(clienteA.IdCliente, oi.IdOrdenIngreso);
        var ajeno = await servicio.ObtenerDetalleAsync(clienteB.IdCliente, oi.IdOrdenIngreso);

        // Assert
        Assert.NotNull(propio);
        Assert.Equal("OI-DET-01", propio!.Orden.Correlativo);
        Assert.Single(propio.Lineas);
        Assert.Null(ajeno);

        bitacoraMock.Verify(b => b.CrearBitacoraAsync(
            "Consultar Detalle de Ingreso", "Ingresos", "DetOrdenIngreso", oi.IdOrdenIngreso.ToString(),
            ResultadoBitacora.Exito, It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<string?>()), Times.Once);
        bitacoraMock.Verify(b => b.CrearBitacoraAsync(
            "Consultar Detalle de Ingreso", "Ingresos", "DetOrdenIngreso", oi.IdOrdenIngreso.ToString(),
            ResultadoBitacora.Fallido, It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<string?>()), Times.Once);
    }

    // ============================================================
    // PU-43 · Consulta de despachos en BD (constancias, anuladas y detalle)
    // ============================================================
    [Fact]
    public async Task DespachoService_ObtenerDespachosAsync_ExcluyeAnuladasAjenasYFiltraPorEstadoYGuia()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var ctx = fabrica.Contexto;

        var clienteA = SembradorDatosPruebas.CrearCliente(ctx, "Cliente Desp A", "20500000021");
        var clienteB = SembradorDatosPruebas.CrearCliente(ctx, "Cliente Desp B", "20500000022");
        var unidad = SembradorDatosPruebas.CrearUnidadBulto(ctx);
        var prodA = SembradorDatosPruebas.CrearProducto(ctx, clienteA.IdCliente, unidad.IdUnidadBulto, "P-DESP");
        var prodB = SembradorDatosPruebas.CrearProducto(ctx, clienteB.IdCliente, unidad.IdUnidadBulto, "P-DESP");

        var oiA = SembradorDatosPruebas.CrearOrdenIngreso(ctx, clienteA.IdCliente, unidad.IdUnidadBulto, "OI-DESP-A");
        var detOiA = SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oiA.IdOrdenIngreso, prodA.IdProducto, unidad.IdUnidadBulto, 300m, "L-D1");
        var oiB = SembradorDatosPruebas.CrearOrdenIngreso(ctx, clienteB.IdCliente, unidad.IdUnidadBulto, "OI-DESP-B");
        var detOiB = SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oiB.IdOrdenIngreso, prodB.IdProducto, unidad.IdUnidadBulto, 100m, "L-D2");

        // Despacho 1: Entrega parcial (100 autorizados, 40 entregados con constancia)
        var retParcial = SembradorDatosPruebas.CrearRetiroAutorizado(ctx, clienteA.IdCliente, oiA.IdOrdenIngreso, detOiA.IdDetOrdenIngreso, 100m, "AR-PARC");
        retParcial.SerieGuia = "T001";
        retParcial.NumeroGuia = "0000123";
        ctx.SaveChanges();
        SembradorDatosPruebas.CrearEntregaConstancia(ctx, clienteA.IdCliente, retParcial, 40m, "CE-PARC");

        // Despacho 2: Pendiente de retiro (sin constancia)
        SembradorDatosPruebas.CrearRetiroAutorizado(ctx, clienteA.IdCliente, oiA.IdOrdenIngreso, detOiA.IdDetOrdenIngreso, 50m, "AR-PEND");

        // Despacho 3: Anulado (debe excluirse siempre)
        SembradorDatosPruebas.CrearRetiroAutorizado(ctx, clienteA.IdCliente, oiA.IdOrdenIngreso, detOiA.IdDetOrdenIngreso, 25m, "AR-ANUL", anulada: true);

        // Despacho 4: De Cliente B (debe excluirse)
        SembradorDatosPruebas.CrearRetiroAutorizado(ctx, clienteB.IdCliente, oiB.IdOrdenIngreso, detOiB.IdDetOrdenIngreso, 30m, "AR-AJEN");

        var bitacoraMock = new Mock<IBitacoraService>();
        var servicio = new DespachoServiceSql(ctx, bitacoraMock.Object);

        // Act
        var todosClienteA = await servicio.ObtenerDespachosAsync(clienteA.IdCliente);
        var soloParcialPorGuia = await servicio.ObtenerDespachosAsync(clienteA.IdCliente, new DespachosFiltro
        {
            Buscar = "T001-0000123",
            Estado = EstadoDespacho.Parcial
        });

        // Assert
        Assert.Equal(2, todosClienteA.Count); // excluye anulado y ajeno
        Assert.DoesNotContain(todosClienteA, d => d.Correlativo == "AR-ANUL" || d.Correlativo == "AR-AJEN");

        var parcial = Assert.Single(soloParcialPorGuia);
        Assert.Equal("AR-PARC", parcial.Correlativo);
        Assert.Equal(EstadoDespacho.Parcial, parcial.Estado);
        Assert.Equal(100m, parcial.TotalBultos);
        Assert.Equal(40m, parcial.TotalEntregados);
        Assert.True(parcial.TieneConstancia);
    }

    [Fact]
    public async Task DespachoService_ObtenerDetalleAsync_DevuelveConstanciaParaPropietarioYNullParaAjenoOAnulada()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var ctx = fabrica.Contexto;

        var clienteA = SembradorDatosPruebas.CrearCliente(ctx, "Cliente Det A", "20500000031");
        var clienteB = SembradorDatosPruebas.CrearCliente(ctx, "Cliente Det B", "20500000032");
        var unidad = SembradorDatosPruebas.CrearUnidadBulto(ctx);
        var prodA = SembradorDatosPruebas.CrearProducto(ctx, clienteA.IdCliente, unidad.IdUnidadBulto);
        var oiA = SembradorDatosPruebas.CrearOrdenIngreso(ctx, clienteA.IdCliente, unidad.IdUnidadBulto, "OI-DD-A");
        var detOiA = SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oiA.IdOrdenIngreso, prodA.IdProducto, unidad.IdUnidadBulto, 120m, "L-DD");

        var retEntregado = SembradorDatosPruebas.CrearRetiroAutorizado(ctx, clienteA.IdCliente, oiA.IdOrdenIngreso, detOiA.IdDetOrdenIngreso, 60m, "AR-OK");
        SembradorDatosPruebas.CrearEntregaConstancia(ctx, clienteA.IdCliente, retEntregado, 60m, "CE-9001");
        var retAnulado = SembradorDatosPruebas.CrearRetiroAutorizado(ctx, clienteA.IdCliente, oiA.IdOrdenIngreso, detOiA.IdDetOrdenIngreso, 20m, "AR-DEL", anulada: true);

        var bitacoraMock = new Mock<IBitacoraService>();
        var servicio = new DespachoServiceSql(ctx, bitacoraMock.Object);

        // Act
        var propio = await servicio.ObtenerDetalleAsync(clienteA.IdCliente, retEntregado.IdAutorizacionRetiro);
        var ajeno = await servicio.ObtenerDetalleAsync(clienteB.IdCliente, retEntregado.IdAutorizacionRetiro);
        var anulado = await servicio.ObtenerDetalleAsync(clienteA.IdCliente, retAnulado.IdAutorizacionRetiro);

        // Assert
        Assert.NotNull(propio);
        Assert.Equal("CE-9001", propio!.NumeroConstancia);
        Assert.Equal(EstadoDespacho.Entregado, propio.Autorizacion.Estado);
        Assert.Null(ajeno);
        Assert.Null(anulado);
    }
}
