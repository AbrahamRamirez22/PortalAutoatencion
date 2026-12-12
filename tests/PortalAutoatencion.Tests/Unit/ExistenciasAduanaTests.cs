// ============================================================
// ExistenciasAduanaTests
// PU-01 · Clasificación de permanencia aduanera
// Trazabilidad: CU01 RN02–RN03 · OE3 (control de plazos aduaneros)
// Prueba la regla EstadoAduanero.SegunDias: según los días que
// faltan para el vencimiento, el lote queda Vencido, Por Vencer
// o En Plazo (umbral de alerta: 30 días).
// ============================================================

using Moq;
using PortalAutoatencion.Tests.Infraestructura;
using PortalAutoatencion.Web.Services;
using PortalAutoatencion.Web.Services.Sql;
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

    // ============================================================
    // PU-29 · Cálculo de saldo por lote y exclusión de lotes agotados
    // Trazabilidad: CU01 Consultar existencias · RN01 (saldo > 0)
    //               · RN03 (orden por urgencia) · auditoría en bitácora
    // Prueba ExistenciaServiceSql.ObtenerExistenciasAsync contra SQLite.
    // ============================================================
    [Fact]
    public async Task ObtenerExistenciasAsync_ConRetirosParcialesYTotales_CalculaSaldoYExcluyeAgotados()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        var unidad = SembradorDatosPruebas.CrearUnidadBulto(fabrica.Contexto, "CJ", "Caja");
        var producto = SembradorDatosPruebas.CrearProducto(
            fabrica.Contexto, cliente.IdCliente, unidad.IdUnidadBulto, "PRD-A1", "Repuestos Industriales");

        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var orden = SembradorDatosPruebas.CrearOrdenIngreso(
            fabrica.Contexto, cliente.IdCliente, unidad.IdUnidadBulto, "OI-1001",
            esAduanero: true, fechaVencimientoRegimen: hoy.AddDays(15), cantidadBultos: 120m);

        // Lote 1: ingresan 100, salen 30 + 25 → saldo esperado = 45
        var loteConSaldo = SembradorDatosPruebas.CrearDetalleOrdenIngreso(
            fabrica.Contexto, orden.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 100m, "LOTE-ACTIVO");
        SembradorDatosPruebas.CrearRetiroAutorizado(
            fabrica.Contexto, cliente.IdCliente, orden.IdOrdenIngreso, loteConSaldo.IdDetOrdenIngreso, 30m, "AR-001");
        SembradorDatosPruebas.CrearRetiroAutorizado(
            fabrica.Contexto, cliente.IdCliente, orden.IdOrdenIngreso, loteConSaldo.IdDetOrdenIngreso, 25m, "AR-002");

        // Lote 2: ingresan 20, salen 20 → saldo 0, debe quedar excluido
        var loteAgotado = SembradorDatosPruebas.CrearDetalleOrdenIngreso(
            fabrica.Contexto, orden.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 20m, "LOTE-AGOTADO");
        SembradorDatosPruebas.CrearRetiroAutorizado(
            fabrica.Contexto, cliente.IdCliente, orden.IdOrdenIngreso, loteAgotado.IdDetOrdenIngreso, 20m, "AR-003");

        var bitacoraFalsa = new Mock<IBitacoraService>();
        var servicio = new ExistenciaServiceSql(fabrica.Contexto, bitacoraFalsa.Object);

        // Act
        var resultado = await servicio.ObtenerExistenciasAsync(cliente.IdCliente);

        // Assert
        var unico = Assert.Single(resultado);
        Assert.Equal("LOTE-ACTIVO", unico.Lote);
        Assert.Equal(45m, unico.SaldoBultos);
        Assert.Equal("CJ", unico.UnidadBulto);
        Assert.Equal(EstadoAduanero.PorVencer, unico.Estado);

        // Registra la consulta exitosa en bitácora
        Assert.Single(bitacoraFalsa.Invocations);
        Assert.Equal("Consultar Existencias", bitacoraFalsa.Invocations[0].Arguments[0]);
    }

    // ============================================================
    // PU-30 · Segregación estricta por cliente y filtros de existencias
    // Trazabilidad: CU01 Consultar existencias · aislamiento multi-cliente
    //               y filtros por búsqueda, tipo y estado aduanero
    // Prueba que Cliente A jamás acceda a lotes de Cliente B.
    // ============================================================
    [Fact]
    public async Task ObtenerExistenciasAsync_DosClientes_DevuelveSoloLotesDelClienteSolicitadoYOrdenados()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var clienteA = SembradorDatosPruebas.CrearCliente(fabrica.Contexto, "Cliente Demo A S.A.C.", "20100000001");
        var clienteB = SembradorDatosPruebas.CrearCliente(fabrica.Contexto, "Cliente Demo B S.A.C.", "20100000002");
        var unidad = SembradorDatosPruebas.CrearUnidadBulto(fabrica.Contexto, "BLT", "Bulto");

        var prodA = SembradorDatosPruebas.CrearProducto(
            fabrica.Contexto, clienteA.IdCliente, unidad.IdUnidadBulto, "COD-A", "Insumo Químico A");
        var prodB = SembradorDatosPruebas.CrearProducto(
            fabrica.Contexto, clienteB.IdCliente, unidad.IdUnidadBulto, "COD-B", "Insumo Reservado B");

        var hoy = DateOnly.FromDateTime(DateTime.Today);

        // Cliente A: 1 orden nacionalizada + 1 aduanera vencida (esta última debe aparecer primero)
        var ordenANac = SembradorDatosPruebas.CrearOrdenIngreso(
            fabrica.Contexto, clienteA.IdCliente, unidad.IdUnidadBulto, "OI-A-NAC",
            esAduanero: false, fechaVencimientoRegimen: null, cantidadBultos: 15m);
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(
            fabrica.Contexto, ordenANac.IdOrdenIngreso, prodA.IdProducto, unidad.IdUnidadBulto, 15m, "LOTE-NAC");

        var ordenAVenc = SembradorDatosPruebas.CrearOrdenIngreso(
            fabrica.Contexto, clienteA.IdCliente, unidad.IdUnidadBulto, "OI-A-VENC",
            esAduanero: true, fechaVencimientoRegimen: hoy.AddDays(-3), cantidadBultos: 10m);
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(
            fabrica.Contexto, ordenAVenc.IdOrdenIngreso, prodA.IdProducto, unidad.IdUnidadBulto, 10m, "LOTE-VENC");

        // Cliente B: su mercadería no debe filtrarse al consultar Cliente A
        var ordenB = SembradorDatosPruebas.CrearOrdenIngreso(
            fabrica.Contexto, clienteB.IdCliente, unidad.IdUnidadBulto, "OI-B-001",
            esAduanero: true, fechaVencimientoRegimen: hoy.AddDays(5), cantidadBultos: 50m);
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(
            fabrica.Contexto, ordenB.IdOrdenIngreso, prodB.IdProducto, unidad.IdUnidadBulto, 50m, "LOTE-SECRETO-B");

        var servicio = new ExistenciaServiceSql(fabrica.Contexto, new Mock<IBitacoraService>().Object);

        // Act
        var todasA = await servicio.ObtenerExistenciasAsync(clienteA.IdCliente);
        var soloAduaneroA = await servicio.ObtenerExistenciasAsync(
            clienteA.IdCliente, new ExistenciasFiltro { Tipo = "Aduanero", Estado = EstadoAduanero.Vencido });
        var busquedaTextoB = await servicio.ObtenerExistenciasAsync(
            clienteA.IdCliente, new ExistenciasFiltro { Buscar = "LOTE-SECRETO-B" });

        // Assert
        Assert.Equal(2, todasA.Count);
        Assert.DoesNotContain(todasA, e => e.Lote == "LOTE-SECRETO-B");
        Assert.Equal(new[] { "LOTE-VENC", "LOTE-NAC" }, todasA.Select(e => e.Lote));

        var filtrado = Assert.Single(soloAduaneroA);
        Assert.Equal("LOTE-VENC", filtrado.Lote);

        Assert.Empty(busquedaTextoB);
    }

    // ============================================================
    // PU-31 · Conteo de órdenes aduaneras por vencer en umbral
    // Trazabilidad: CU01 · OE3 (control de vencimientos aduaneros)
    // Prueba ExistenciaServiceSql.CantidadLotesPorvencerAsync: solo
    // cuenta órdenes aduaneras con saldo > 0 dentro de los 30 días.
    // ============================================================
    [Fact]
    public async Task CantidadLotesPorvencerAsync_MezclaDeOrdenes_CuentaSoloAduanerasEnUmbralConSaldo()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var cliente = SembradorDatosPruebas.CrearCliente(fabrica.Contexto);
        var unidad = SembradorDatosPruebas.CrearUnidadBulto(fabrica.Contexto);
        var producto = SembradorDatosPruebas.CrearProducto(fabrica.Contexto, cliente.IdCliente, unidad.IdUnidadBulto);
        var hoy = DateOnly.FromDateTime(DateTime.Today);

        // 1) Aduanera vence en 10 días con saldo > 0 → SÍ cuenta
        var enUmbralSinRetiros = SembradorDatosPruebas.CrearOrdenIngreso(
            fabrica.Contexto, cliente.IdCliente, unidad.IdUnidadBulto, "OI-CUENTA-1",
            esAduanero: true, fechaVencimientoRegimen: hoy.AddDays(10));
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(
            fabrica.Contexto, enUmbralSinRetiros.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 40m, "L1");

        // 2) Aduanera vence hoy (borde 0 días) con retiro parcial → SÍ cuenta
        var enBordeHoy = SembradorDatosPruebas.CrearOrdenIngreso(
            fabrica.Contexto, cliente.IdCliente, unidad.IdUnidadBulto, "OI-CUENTA-2",
            esAduanero: true, fechaVencimientoRegimen: hoy);
        var detBorde = SembradorDatosPruebas.CrearDetalleOrdenIngreso(
            fabrica.Contexto, enBordeHoy.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 30m, "L2");
        SembradorDatosPruebas.CrearRetiroAutorizado(
            fabrica.Contexto, cliente.IdCliente, enBordeHoy.IdOrdenIngreso, detBorde.IdDetOrdenIngreso, 10m, "AR-L2");

        // 3) Aduanera vence en 5 días pero totalmente despachada → NO cuenta
        var agotada = SembradorDatosPruebas.CrearOrdenIngreso(
            fabrica.Contexto, cliente.IdCliente, unidad.IdUnidadBulto, "OI-NO-AGOTADA",
            esAduanero: true, fechaVencimientoRegimen: hoy.AddDays(5));
        var detAgotada = SembradorDatosPruebas.CrearDetalleOrdenIngreso(
            fabrica.Contexto, agotada.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 25m, "L3");
        SembradorDatosPruebas.CrearRetiroAutorizado(
            fabrica.Contexto, cliente.IdCliente, agotada.IdOrdenIngreso, detAgotada.IdDetOrdenIngreso, 25m, "AR-L3");

        // 4) Aduanera vence en 45 días (fuera de umbral de 30) → NO cuenta
        var fueraUmbral = SembradorDatosPruebas.CrearOrdenIngreso(
            fabrica.Contexto, cliente.IdCliente, unidad.IdUnidadBulto, "OI-NO-LEJOS",
            esAduanero: true, fechaVencimientoRegimen: hoy.AddDays(45));
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(
            fabrica.Contexto, fueraUmbral.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 15m, "L4");

        // 5) Aduanera vencida ayer (-1 día) → NO cuenta
        var yaVencida = SembradorDatosPruebas.CrearOrdenIngreso(
            fabrica.Contexto, cliente.IdCliente, unidad.IdUnidadBulto, "OI-NO-VENCIDA",
            esAduanero: true, fechaVencimientoRegimen: hoy.AddDays(-1));
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(
            fabrica.Contexto, yaVencida.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 15m, "L5");

        // 6) Nacionalizada dentro de los 10 días → NO cuenta
        var nacionalizada = SembradorDatosPruebas.CrearOrdenIngreso(
            fabrica.Contexto, cliente.IdCliente, unidad.IdUnidadBulto, "OI-NO-NAC",
            esAduanero: false, fechaVencimientoRegimen: hoy.AddDays(10));
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(
            fabrica.Contexto, nacionalizada.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 15m, "L6");

        var servicio = new ExistenciaServiceSql(fabrica.Contexto, new Mock<IBitacoraService>().Object);

        // Act
        var cantidad = await servicio.CantidadLotesPorvencerAsync(diasUmbral: 30);

        // Assert
        Assert.Equal(2, cantidad);
    }
}
