// ============================================================
// IndicadoresBitacoraTests
// PU-13 · Resumen de la bitácora de auditoría
// Trazabilidad: Módulo 3.13 Bitácora · trazabilidad de accesos
//               (Exitoso / Fallido por usuario)
// Prueba BitacoraViewModel: cuenta los registros exitosos y
// fallidos, y los usuarios distintos que aparecen.
// También ResultadoBitacora.Nombre (lo que ve la pantalla).
// ============================================================

using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PortalAutoatencion.Tests.Infraestructura;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Citas;
using PortalAutoatencion.Web.Models.Tablero;
using PortalAutoatencion.Web.Models.Usuarios;
using PortalAutoatencion.Web.Services;
using PortalAutoatencion.Web.Services.Sql;
using PortalAutoatencion.Web.Models.Auditoria;

namespace PortalAutoatencion.Tests.Unit;

public class IndicadoresBitacoraTests
{
    private static BitacoraItem Registro(string usuario, string resultado) =>
        new() { Usuario = usuario, Resultado = resultado, Modulo = "Cuenta", Accion = "Login", FechaHora = DateTime.Now };

    [Fact]
    public void Resumen_RegistrosMixtos_CuentaExitososFallidosYUsuarios()
    {
        // Arrange: 2 usuarios; 3 accesos exitosos y 2 fallidos
        var modelo = new BitacoraViewModel
        {
            Items =
            [
                Registro("admin@portal.pe", ResultadoBitacora.Exito),
                Registro("admin@portal.pe", ResultadoBitacora.Exito),
                Registro("cliente@alicorp.pe", ResultadoBitacora.Fallido),
                Registro("cliente@alicorp.pe", ResultadoBitacora.Fallido),
                Registro("cliente@alicorp.pe", ResultadoBitacora.Exito),
            ]
        };

        // Act + Assert
        Assert.Equal(3, modelo.Exitosos);
        Assert.Equal(2, modelo.Fallidos);
        Assert.Equal(2, modelo.Usuarios);
    }

    [Fact]
    public void Resumen_SinRegistros_TodoEnCero()
    {
        // Arrange
        var modelo = new BitacoraViewModel();

        // Act + Assert
        Assert.Equal(0, modelo.Exitosos);
        Assert.Equal(0, modelo.Fallidos);
        Assert.Equal(0, modelo.Usuarios);
    }

    [Theory]
    [InlineData(ResultadoBitacora.Exito, "Éxito")]
    [InlineData(ResultadoBitacora.Fallido, "Fallido")]
    public void Nombre_SegunResultado_DevuelveTextoDePantalla(string resultado, string esperado)
    {
        // Act + Assert
        Assert.Equal(esperado, ResultadoBitacora.Nombre(resultado));
    }

    // ============================================================
    // PU-37 · Fórmulas de IndicadorItem y denominador cero (SinDatos)
    // ============================================================
    [Theory]
    [InlineData(2, 3, 100, 66.7, false, false, "2 de 3")]
    [InlineData(3, 5, 60, 60.0, false, true, "3 de 5")]
    [InlineData(4, 4, 100, 100.0, false, true, "4 de 4")]
    [InlineData(0, 0, 100, 0.0, true, false, "Sin datos en el periodo")]
    [InlineData(0, 0, 0, 0.0, true, false, "Sin datos en el periodo")]
    public void IndicadorItemDesde_CasosConYSinDenominador_CalculaRedondeoMetaYSinDatos(
        int numerador, int denominador, decimal meta,
        decimal valorEsperado, bool sinDatosEsperado, bool cumpleMetaEsperado, string detalleEsperado)
    {
        // Act
        var item = IndicadorItem.Desde("IND", "Indicador de prueba", meta, numerador, denominador);

        // Assert
        Assert.Equal(valorEsperado, item.Valor);
        Assert.Equal(sinDatosEsperado, item.SinDatos);
        Assert.Equal(cumpleMetaEsperado, item.CumpleMeta);
        Assert.Equal(detalleEsperado, item.Detalle);
    }

    [Fact]
    public async Task CalcularIndicadoresAsync_SinRegistrosEnPeriodo_DevuelveSinDatosSinError()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var servicio = new TableroServiceSql(
            fabrica.Contexto,
            Mock.Of<IExistenciaService>(),
            Mock.Of<IIngresoService>(),
            Mock.Of<IDespachoService>());

        var ahora = new DateTime(2026, 11, 20, 12, 0, 0);
        var desde = new DateTime(2026, 11, 1);
        var hasta = new DateTime(2026, 11, 30);

        // Act
        var indicadores = await servicio.CalcularIndicadoresAsync(ahora, desde, hasta);

        // Assert
        Assert.Equal(4, indicadores.Count);
        Assert.Equal(["PCR", "PA", "PCA", "PCL"], indicadores.Select(i => i.Codigo).ToArray());
        Assert.All(indicadores, ind =>
        {
            Assert.True(ind.SinDatos);
            Assert.Equal(0m, ind.Valor);
            Assert.False(ind.CumpleMeta);
            Assert.Equal("Sin datos en el periodo", ind.Detalle);
        });
    }

    // ============================================================
    // PU-38 · Cálculo real de PCR, PA, PCA y PCL con Desde/Hasta en BD
    // ============================================================
    [Fact]
    public async Task CalcularIndicadoresAsync_ConDatosDelPeriodoYFueraDeRango_CalculaPcrPaPcaYPcl()
    {
        // Arrange: periodo evaluado noviembre 2026, fecha actual 20/11/2026
        using var fabrica = new FabricaDbContextPruebas();
        var ctx = fabrica.Contexto;
        var ahora = new DateTime(2026, 11, 20, 12, 0, 0);
        var desde = new DateTime(2026, 11, 1);
        var hasta = new DateTime(2026, 11, 30);

        var cliente = SembradorDatosPruebas.CrearCliente(ctx);
        var usuarioCliente = SembradorDatosPruebas.CrearUsuario(ctx, "cli.ind@demo.test", Perfiles.Cliente, cliente.IdCliente);
        var usuarioAdmin = SembradorDatosPruebas.CrearUsuario(ctx, "admin.ind@demo.test", Perfiles.Administrador);

        // --- 1. Datos PCR: 2 en plazo + 1 tarde = 2/3 (66.7%); se excluyen 1 futuro pendiente y 1 de octubre ---
        var reporte = SembradorDatosPruebas.CrearReporteProgramado(ctx, cliente.IdCliente);
        SembradorDatosPruebas.CrearEjecucionReporte(ctx, reporte.IdReporteProgramado,
            new DateTime(2026, 11, 5, 9, 0, 0), "Enviado", new DateTime(2026, 11, 5, 8, 50, 0));
        SembradorDatosPruebas.CrearEjecucionReporte(ctx, reporte.IdReporteProgramado,
            new DateTime(2026, 11, 10, 9, 0, 0), "Enviado", new DateTime(2026, 11, 10, 9, 0, 0));
        SembradorDatosPruebas.CrearEjecucionReporte(ctx, reporte.IdReporteProgramado,
            new DateTime(2026, 11, 15, 9, 0, 0), "Enviado", new DateTime(2026, 11, 15, 9, 10, 0));
        SembradorDatosPruebas.CrearEjecucionReporte(ctx, reporte.IdReporteProgramado,
            new DateTime(2026, 11, 25, 9, 0, 0), "Pendiente", null);
        SembradorDatosPruebas.CrearEjecucionReporte(ctx, reporte.IdReporteProgramado,
            new DateTime(2026, 10, 20, 9, 0, 0), "Enviado", new DateTime(2026, 10, 20, 8, 55, 0));

        // --- 2. Datos PA: CAP = 3 (Cliente + Exitoso + Consultar* en módulos válidos), SCT = 2 => 3/5 (60.0%) ---
        SembradorDatosPruebas.CrearRegistroBitacora(ctx, usuarioCliente.IdUsuarioPortal, usuarioCliente.Correo,
            "Existencias", "Consultar Existencias", ResultadoBitacora.Exito, new DateTime(2026, 11, 4, 10, 0, 0));
        SembradorDatosPruebas.CrearRegistroBitacora(ctx, usuarioCliente.IdUsuarioPortal, usuarioCliente.Correo,
            "Ingresos", "Consultar Ingresos", ResultadoBitacora.Exito, new DateTime(2026, 11, 8, 11, 0, 0));
        SembradorDatosPruebas.CrearRegistroBitacora(ctx, usuarioCliente.IdUsuarioPortal, usuarioCliente.Correo,
            "Facturas", "Consultar Facturas", ResultadoBitacora.Exito, new DateTime(2026, 11, 12, 12, 0, 0));
        // Excluidos de CAP: fallido, perfil Admin, módulo fuera de lista y fuera de periodo
        SembradorDatosPruebas.CrearRegistroBitacora(ctx, usuarioCliente.IdUsuarioPortal, usuarioCliente.Correo,
            "Despachos", "Consultar Despachos", ResultadoBitacora.Fallido, new DateTime(2026, 11, 13, 12, 0, 0));
        SembradorDatosPruebas.CrearRegistroBitacora(ctx, usuarioAdmin.IdUsuarioPortal, usuarioAdmin.Correo,
            "Existencias", "Consultar Existencias", ResultadoBitacora.Exito, new DateTime(2026, 11, 14, 12, 0, 0));
        SembradorDatosPruebas.CrearRegistroBitacora(ctx, usuarioCliente.IdUsuarioPortal, usuarioCliente.Correo,
            "Autenticación", "Iniciar Sesión", ResultadoBitacora.Exito, new DateTime(2026, 11, 14, 12, 5, 0));
        SembradorDatosPruebas.CrearRegistroBitacora(ctx, usuarioCliente.IdUsuarioPortal, usuarioCliente.Correo,
            "Existencias", "Consultar Existencias", ResultadoBitacora.Exito, new DateTime(2026, 10, 29, 12, 0, 0));

        SembradorDatosPruebas.CrearConsultaTradicional(ctx, cliente.IdCliente, usuarioAdmin.IdUsuarioPortal,
            new DateTime(2026, 11, 6, 9, 0, 0), "Correo", "Existencias");
        SembradorDatosPruebas.CrearConsultaTradicional(ctx, cliente.IdCliente, usuarioAdmin.IdUsuarioPortal,
            new DateTime(2026, 11, 18, 15, 0, 0), "WhatsApp", "Facturas");
        SembradorDatosPruebas.CrearConsultaTradicional(ctx, cliente.IdCliente, usuarioAdmin.IdUsuarioPortal,
            new DateTime(2026, 10, 25, 15, 0, 0), "WhatsApp", "Existencias");

        // --- 3. Datos PCA: regla activa 30 días (límite = 20/11 + 30 = 20/12), regla inactiva 60 días ignorada ---
        var reglaActiva = SembradorDatosPruebas.CrearReglaAlerta(ctx, 30, activo: true);
        SembradorDatosPruebas.CrearReglaAlerta(ctx, 60, activo: false);

        var unidad = SembradorDatosPruebas.CrearUnidadBulto(ctx);
        var producto = SembradorDatosPruebas.CrearProducto(ctx, cliente.IdCliente, unidad.IdUnidadBulto);

        // Orden 1: en umbral con saldo (100 - 40 = 60) y alerta Enviada => cuenta en LAV y LAE
        var oi1 = SembradorDatosPruebas.CrearOrdenIngreso(ctx, cliente.IdCliente, unidad.IdUnidadBulto,
            "OI-PCA-1", esAduanero: true, fechaVencimientoRegimen: new DateOnly(2026, 11, 28));
        var det1 = SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oi1.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 100m, "L-1");
        var ret1 = SembradorDatosPruebas.CrearRetiroAutorizado(ctx, cliente.IdCliente, oi1.IdOrdenIngreso, det1.IdDetOrdenIngreso, 40m, "AR-PCA-1");
        SembradorDatosPruebas.CrearEntregaConstancia(ctx, cliente.IdCliente, ret1, 40m, "CE-PCA-1");
        SembradorDatosPruebas.CrearAlertaAduanera(ctx, oi1.IdOrdenIngreso, reglaActiva.IdRegla, new DateOnly(2026, 11, 28), "Enviada");

        // Orden 2: en umbral con saldo (50) y alerta Error (no Enviada) => cuenta en LAV, no en LAE
        var oi2 = SembradorDatosPruebas.CrearOrdenIngreso(ctx, cliente.IdCliente, unidad.IdUnidadBulto,
            "OI-PCA-2", esAduanero: true, fechaVencimientoRegimen: new DateOnly(2026, 12, 10));
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oi2.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 50m, "L-2");
        SembradorDatosPruebas.CrearAlertaAduanera(ctx, oi2.IdOrdenIngreso, reglaActiva.IdRegla, new DateOnly(2026, 12, 10), "Error");

        // Orden 3: en umbral pero agotada por constancia (30 - 30 = 0) => excluida de LAV
        var oi3 = SembradorDatosPruebas.CrearOrdenIngreso(ctx, cliente.IdCliente, unidad.IdUnidadBulto,
            "OI-PCA-3", esAduanero: true, fechaVencimientoRegimen: new DateOnly(2026, 12, 5));
        var det3 = SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oi3.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 30m, "L-3");
        var ret3 = SembradorDatosPruebas.CrearRetiroAutorizado(ctx, cliente.IdCliente, oi3.IdOrdenIngreso, det3.IdDetOrdenIngreso, 30m, "AR-PCA-3");
        SembradorDatosPruebas.CrearEntregaConstancia(ctx, cliente.IdCliente, ret3, 30m, "CE-PCA-3");

        // Orden 4: fuera de umbral de 30 días (vence 05/01/2027) => excluida de LAV
        var oi4 = SembradorDatosPruebas.CrearOrdenIngreso(ctx, cliente.IdCliente, unidad.IdUnidadBulto,
            "OI-PCA-4", esAduanero: true, fechaVencimientoRegimen: new DateOnly(2027, 1, 5));
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oi4.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 25m, "L-4");

        // --- 4. Datos PCL: 3 Portal + 1 WhatsApp = 3/4 (75.0%); se excluyen 1 Cancelada y 1 de octubre ---
        var franja = SembradorDatosPruebas.CrearFranjaHoraria(ctx, 1, capacidad: 5);
        SembradorDatosPruebas.CrearCita(ctx, cliente.IdCliente, usuarioCliente.IdUsuarioPortal, franja.IdFranjaHoraria,
            new DateOnly(2026, 11, 5), EstadoCita.Aprobada, "AAA-101");
        SembradorDatosPruebas.CrearCita(ctx, cliente.IdCliente, usuarioCliente.IdUsuarioPortal, franja.IdFranjaHoraria,
            new DateOnly(2026, 11, 10), EstadoCita.Pendiente, "AAA-102");
        SembradorDatosPruebas.CrearCita(ctx, cliente.IdCliente, usuarioCliente.IdUsuarioPortal, franja.IdFranjaHoraria,
            new DateOnly(2026, 11, 15), EstadoCita.Atendida, "AAA-103");

        var citaExterna = SembradorDatosPruebas.CrearCita(ctx, cliente.IdCliente, usuarioAdmin.IdUsuarioPortal, franja.IdFranjaHoraria,
            new DateOnly(2026, 11, 18), EstadoCita.Aprobada, "AAA-104");
        citaExterna.Canal = "WhatsApp";

        var citaCancelada = SembradorDatosPruebas.CrearCita(ctx, cliente.IdCliente, usuarioAdmin.IdUsuarioPortal, franja.IdFranjaHoraria,
            new DateOnly(2026, 11, 19), EstadoCita.Cancelada, "AAA-105");
        citaCancelada.Canal = "Correo";

        SembradorDatosPruebas.CrearCita(ctx, cliente.IdCliente, usuarioCliente.IdUsuarioPortal, franja.IdFranjaHoraria,
            new DateOnly(2026, 10, 28), EstadoCita.Atendida, "AAA-106");
        ctx.SaveChanges();

        var servicio = new TableroServiceSql(
            ctx,
            Mock.Of<IExistenciaService>(),
            Mock.Of<IIngresoService>(),
            Mock.Of<IDespachoService>());

        // Act
        var indicadores = await servicio.CalcularIndicadoresAsync(ahora, desde, hasta);
        var porCodigo = indicadores.ToDictionary(i => i.Codigo);

        // Assert
        Assert.Equal(66.7m, porCodigo["PCR"].Valor);
        Assert.Equal("2 de 3", porCodigo["PCR"].Detalle);
        Assert.False(porCodigo["PCR"].CumpleMeta);

        Assert.Equal(60.0m, porCodigo["PA"].Valor);
        Assert.Equal("3 de 5", porCodigo["PA"].Detalle);
        Assert.True(porCodigo["PA"].CumpleMeta);

        Assert.Equal(50.0m, porCodigo["PCA"].Valor);
        Assert.Equal("1 de 2", porCodigo["PCA"].Detalle);
        Assert.False(porCodigo["PCA"].CumpleMeta);

        Assert.Equal(75.0m, porCodigo["PCL"].Valor);
        Assert.Equal("3 de 4", porCodigo["PCL"].Detalle);
        Assert.True(porCodigo["PCL"].CumpleMeta);
    }

    [Fact]
    public async Task ObtenerTableroOperacionesAsync_ConRangoExplicito_PropagaPeriodoYResumen()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var ctx = fabrica.Contexto;
        SembradorDatosPruebas.CrearCliente(ctx, "Cliente Activo", "20111111111", portalActivo: true);
        SembradorDatosPruebas.CrearCliente(ctx, "Cliente Inactivo", "20222222222", portalActivo: false);

        var existenciasMock = new Mock<IExistenciaService>();
        existenciasMock.Setup(e => e.CantidadLotesPorvencerAsync(It.IsAny<int>())).ReturnsAsync(4);

        var servicio = new TableroServiceSql(
            ctx,
            existenciasMock.Object,
            Mock.Of<IIngresoService>(),
            Mock.Of<IDespachoService>());

        var desde = new DateTime(2026, 10, 1);
        var hasta = new DateTime(2026, 10, 31);

        // Act
        var tablero = await servicio.ObtenerTableroOperacionesAsync(desde, hasta);

        // Assert
        Assert.Equal(desde, tablero.Desde);
        Assert.Equal(hasta, tablero.Hasta);
        Assert.Equal(1, tablero.ClientesActivos);
        Assert.Equal(4, tablero.LotesPorVencer);
        Assert.Equal(4, tablero.Indicadores.Count);
    }

    // ============================================================
    // PU-39 · Registro y consulta filtrada de BitacoraServiceSql en BD
    // ============================================================
    [Fact]
    public async Task CrearBitacoraAsync_ConUsuarioEnHttpContext_NormalizaIpRecortaDetalleYPersiste()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var ctx = fabrica.Contexto;
        var cliente = SembradorDatosPruebas.CrearCliente(ctx);
        var usuario = SembradorDatosPruebas.CrearUsuario(ctx, "auditoria@demo.test", Perfiles.Cliente, cliente.IdCliente);

        var httpContext = new DefaultHttpContext();
        httpContext.Connection.RemoteIpAddress = IPAddress.IPv6Loopback; // ::1 -> debe normalizarse a 127.0.0.1
        httpContext.Request.Headers.UserAgent = "UnitTestBrowser/1.0";
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, usuario.IdUsuarioPortal.ToString()),
                new Claim(ClaimTypes.Email, usuario.Correo)
            ],
            "Cookies"));

        var accessorMock = new Mock<IHttpContextAccessor>();
        accessorMock.Setup(a => a.HttpContext).Returns(httpContext);

        var servicio = new BitacoraServiceSql(
            ctx,
            NullLogger<AutenticacionServiceSql>.Instance,
            accessorMock.Object);

        var detalleLargo = new string('D', 1200);

        // Act
        var guardado = await servicio.CrearBitacoraAsync(
            "Consultar Existencias", "Existencias", "OrdenIngreso", "10",
            ResultadoBitacora.Exito, detalleLargo);

        // Assert
        Assert.True(guardado);
        var registro = Assert.Single(ctx.Bitacoras);
        Assert.Equal(usuario.IdUsuarioPortal, registro.IdUsuarioPortal);
        Assert.Equal("auditoria@demo.test", registro.UsuarioIntentado);
        Assert.Equal("127.0.0.1", registro.DireccionIP);
        Assert.Equal("UnitTestBrowser/1.0", registro.UserAgent);
        Assert.Equal(1000, registro.Detalle!.Length);
    }

    [Fact]
    public async Task ObtenerAsync_ConFiltrosYModulos_FiltraOrdenaYDevuelveModulosDistintos()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var ctx = fabrica.Contexto;
        var cliente = SembradorDatosPruebas.CrearCliente(ctx);
        var usuario = SembradorDatosPruebas.CrearUsuario(ctx, "filtro@demo.test", Perfiles.Cliente, cliente.IdCliente);

        SembradorDatosPruebas.CrearRegistroBitacora(ctx, usuario.IdUsuarioPortal, usuario.Correo,
            "Facturas", "Descargar PDF", ResultadoBitacora.Fallido, new DateTime(2026, 11, 5, 10, 0, 0), "Error Nubefact");
        SembradorDatosPruebas.CrearRegistroBitacora(ctx, usuario.IdUsuarioPortal, usuario.Correo,
            "Citas", "Solicitar Cita", ResultadoBitacora.Exito, new DateTime(2026, 11, 10, 9, 0, 0), "Cita creada");
        SembradorDatosPruebas.CrearRegistroBitacora(ctx, usuario.IdUsuarioPortal, usuario.Correo,
            "Citas", "Cancelar Cita", ResultadoBitacora.Exito, new DateTime(2026, 11, 12, 16, 0, 0), "Cita cancelada");
        SembradorDatosPruebas.CrearRegistroBitacora(ctx, usuario.IdUsuarioPortal, usuario.Correo,
            "Autenticación", "Iniciar Sesión", ResultadoBitacora.Exito, new DateTime(2026, 11, 20, 8, 0, 0), "Acceso OK");

        var servicio = new BitacoraServiceSql(
            ctx,
            NullLogger<AutenticacionServiceSql>.Instance,
            Mock.Of<IHttpContextAccessor>());

        // Act
        var filtrados = await servicio.ObtenerAsync(new FiltroBitacora
        {
            Desde = new DateTime(2026, 11, 9),
            Hasta = new DateTime(2026, 11, 15),
            Modulo = "Citas",
            Resultado = ResultadoBitacora.Exito,
            Buscar = "Cita"
        }, maximo: 10);

        var modulos = await servicio.ObtenerModulosAsync();

        // Assert
        Assert.Equal(2, filtrados.Count);
        Assert.Equal("Cancelar Cita", filtrados[0].Accion); // orden descendente por FechaHora
        Assert.Equal("Solicitar Cita", filtrados[1].Accion);
        Assert.Equal(["Autenticación", "Citas", "Facturas"], modulos);
    }
}
