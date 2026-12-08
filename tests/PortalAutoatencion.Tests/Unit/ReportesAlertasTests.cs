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
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using PortalAutoatencion.Tests.Infraestructura;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Auditoria;
using PortalAutoatencion.Web.Services;
using PortalAutoatencion.Web.Services.Reporte;
using PortalAutoatencion.Web.Services.Sql;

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

    // ============================================================
    // PU-40 · Motor de alertas aduaneras: reglas activas, saldo y anti-duplicados
    // ============================================================
    [Fact]
    public async Task EjecutarAsync_OrdenesEnDistintosEscenarios_EnviaReglaMasUrgenteYEvitaDuplicados()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var ctx = fabrica.Contexto;
        var hoy = DateOnly.FromDateTime(HoraLocal.Ahora().Date);

        var cliente = SembradorDatosPruebas.CrearCliente(
            ctx, "Cliente Alertas S.A.C.", "20300000001", portalActivo: true,
            correosAlerta: "aduana@cliente.test;operaciones@cliente.test");
        SembradorDatosPruebas.CrearUsuario(ctx, "aduana@cliente.test", Perfiles.Cliente, cliente.IdCliente); // repetido: debe deduplicarse
        SembradorDatosPruebas.CrearReporteProgramado(ctx, cliente.IdCliente); // agrega reportes@demo.test

        var unidad = SembradorDatosPruebas.CrearUnidadBulto(ctx);
        var producto = SembradorDatosPruebas.CrearProducto(ctx, cliente.IdCliente, unidad.IdUnidadBulto);

        var regla7 = SembradorDatosPruebas.CrearReglaAlerta(ctx, 7, activo: true);
        var regla15 = SembradorDatosPruebas.CrearReglaAlerta(ctx, 15, activo: true);
        var regla30 = SembradorDatosPruebas.CrearReglaAlerta(ctx, 30, activo: true);
        SembradorDatosPruebas.CrearReglaAlerta(ctx, 60, activo: false); // inactiva: debe ignorarse

        // Orden 1: vence en 5 días con saldo 60 (100 - 40 por constancia) -> debe tomar la regla más urgente (7 días)
        var oiUrgente = SembradorDatosPruebas.CrearOrdenIngreso(ctx, cliente.IdCliente, unidad.IdUnidadBulto,
            "OI-AL-01", esAduanero: true, fechaVencimientoRegimen: hoy.AddDays(5));
        var det1 = SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oiUrgente.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 100m, "L-AL1");
        var ret1 = SembradorDatosPruebas.CrearRetiroAutorizado(ctx, cliente.IdCliente, oiUrgente.IdOrdenIngreso, det1.IdDetOrdenIngreso, 40m, "AR-AL1");
        SembradorDatosPruebas.CrearEntregaConstancia(ctx, cliente.IdCliente, ret1, 40m, "CE-AL1");

        // Orden 2: vence en 20 días pero ya fue alertada con regla de 30 -> no corresponde nueva alerta aún
        var oiYaAvisada = SembradorDatosPruebas.CrearOrdenIngreso(ctx, cliente.IdCliente, unidad.IdUnidadBulto,
            "OI-AL-02", esAduanero: true, fechaVencimientoRegimen: hoy.AddDays(20));
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oiYaAvisada.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 50m, "L-AL2");
        SembradorDatosPruebas.CrearAlertaAduanera(ctx, oiYaAvisada.IdOrdenIngreso, regla30.IdRegla, hoy.AddDays(20), "Enviada");

        // Orden 3: vence en 10 días pero está agotada por constancia (30 - 30 = 0) -> excluida
        var oiSinSaldo = SembradorDatosPruebas.CrearOrdenIngreso(ctx, cliente.IdCliente, unidad.IdUnidadBulto,
            "OI-AL-03", esAduanero: true, fechaVencimientoRegimen: hoy.AddDays(10));
        var det3 = SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oiSinSaldo.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 30m, "L-AL3");
        var ret3 = SembradorDatosPruebas.CrearRetiroAutorizado(ctx, cliente.IdCliente, oiSinSaldo.IdOrdenIngreso, det3.IdDetOrdenIngreso, 30m, "AR-AL3");
        SembradorDatosPruebas.CrearEntregaConstancia(ctx, cliente.IdCliente, ret3, 30m, "CE-AL3");

        // Orden 4: vence en 45 días (solo dentro de regla inactiva de 60) -> excluida
        var oiFueraUmbral = SembradorDatosPruebas.CrearOrdenIngreso(ctx, cliente.IdCliente, unidad.IdUnidadBulto,
            "OI-AL-04", esAduanero: true, fechaVencimientoRegimen: hoy.AddDays(45));
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oiFueraUmbral.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 20m, "L-AL4");

        List<string>? destinatarios = null;
        var correoMock = new Mock<ICorreoReporteService>();
        correoMock
            .Setup(c => c.EnviarSinAdjuntoAsync(
                It.IsAny<IEnumerable<string>>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<string>, string, string, CancellationToken>((para, _, _, _) => destinatarios = para.ToList())
            .Returns(Task.CompletedTask);

        var bitacoraMock = new Mock<IBitacoraService>();
        var opciones = Options.Create(new ReportesSettings { HoraInicioAlertas = 0, CorreoPruebas = null });
        var servicio = new AlertaAduaneraServiceSql(ctx, correoMock.Object, opciones, bitacoraMock.Object);

        // Act: primera ejecución alerta solo OI-AL-01; segunda ejecución inmediata no debe duplicar
        var primerCiclo = await servicio.EjecutarAsync();
        var segundoCiclo = await servicio.EjecutarAsync();

        // Assert
        Assert.Equal(new ResultadoAlertas(1, 1, 0), primerCiclo);
        Assert.Equal(new ResultadoAlertas(0, 0, 0), segundoCiclo);

        correoMock.Verify(c => c.EnviarSinAdjuntoAsync(
            It.IsAny<IEnumerable<string>>(),
            It.Is<string>(s => s.Contains("Cliente Alertas S.A.C.") && s.Contains("(1 orden(es))")),
            It.Is<string>(html => html.Contains("OI-AL-01") && html.Contains("60")),
            It.IsAny<CancellationToken>()), Times.Once);

        Assert.NotNull(destinatarios);
        Assert.Equal(3, destinatarios!.Count); // aduana, operaciones y reportes@demo.test (sin duplicado)
        Assert.Contains("aduana@cliente.test", destinatarios);
        Assert.Contains("operaciones@cliente.test", destinatarios);
        Assert.Contains("reportes@demo.test", destinatarios);

        var alertaGuardada = await ctx.AlertaVencimientoAduaneros
            .SingleAsync(a => a.IdOrdenIngreso == oiUrgente.IdOrdenIngreso);
        Assert.Equal(regla7.IdRegla, alertaGuardada.IdRegla);
        Assert.NotEqual(regla15.IdRegla, alertaGuardada.IdRegla);
        Assert.Equal("Enviada", alertaGuardada.Estado);
        Assert.Null(alertaGuardada.MensajeError);

        bitacoraMock.Verify(b => b.CrearBitacoraAsync(
            "Ejecutar Alerta Venc.Aduanero",
            "AlertaVencimientoAduanero",
            "AlertaVencimientoAduanero",
            alertaGuardada.IdAlerta.ToString(),
            ResultadoBitacora.Exito,
            It.IsAny<string>(),
            It.IsAny<int?>(),
            It.IsAny<string?>()), Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_AntesDeHoraInicioOSinReglasActivas_NoEnviaNada()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var ctx = fabrica.Contexto;
        var hoy = DateOnly.FromDateTime(HoraLocal.Ahora().Date);

        var cliente = SembradorDatosPruebas.CrearCliente(ctx);
        var unidad = SembradorDatosPruebas.CrearUnidadBulto(ctx);
        var producto = SembradorDatosPruebas.CrearProducto(ctx, cliente.IdCliente, unidad.IdUnidadBulto);
        var oi = SembradorDatosPruebas.CrearOrdenIngreso(ctx, cliente.IdCliente, unidad.IdUnidadBulto,
            "OI-AL-HORA", esAduanero: true, fechaVencimientoRegimen: hoy.AddDays(3));
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oi.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 25m, "L-H1");
        SembradorDatosPruebas.CrearReglaAlerta(ctx, 15, activo: false); // todas inactivas

        var correoMock = new Mock<ICorreoReporteService>();
        var bitacoraMock = new Mock<IBitacoraService>();

        var servicioPorHora = new AlertaAduaneraServiceSql(
            ctx, correoMock.Object, Options.Create(new ReportesSettings { HoraInicioAlertas = 24 }), bitacoraMock.Object);
        var servicioSinReglas = new AlertaAduaneraServiceSql(
            ctx, correoMock.Object, Options.Create(new ReportesSettings { HoraInicioAlertas = 0 }), bitacoraMock.Object);

        // Act
        var resHora = await servicioPorHora.EjecutarAsync();
        var resSinReglas = await servicioSinReglas.EjecutarAsync();

        // Assert
        Assert.Equal(new ResultadoAlertas(0, 0, 0), resHora);
        Assert.Equal(new ResultadoAlertas(0, 0, 0), resSinReglas);
        correoMock.Verify(c => c.EnviarSinAdjuntoAsync(
            It.IsAny<IEnumerable<string>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // ============================================================
    // PU-41 · Motor de alertas: modo pruebas, sin destinatarios y error SMTP
    // ============================================================
    [Fact]
    public async Task EjecutarAsync_ConCorreoPruebas_RedirigeEnvioYMarcaPrefijoPrueba()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var ctx = fabrica.Contexto;
        var hoy = DateOnly.FromDateTime(HoraLocal.Ahora().Date);

        var cliente = SembradorDatosPruebas.CrearCliente(ctx, correosAlerta: "real@cliente.test");
        var unidad = SembradorDatosPruebas.CrearUnidadBulto(ctx);
        var producto = SembradorDatosPruebas.CrearProducto(ctx, cliente.IdCliente, unidad.IdUnidadBulto);
        var oi = SembradorDatosPruebas.CrearOrdenIngreso(ctx, cliente.IdCliente, unidad.IdUnidadBulto,
            "OI-AL-QA", esAduanero: true, fechaVencimientoRegimen: hoy.AddDays(4));
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oi.IdOrdenIngreso, producto.IdProducto, unidad.IdUnidadBulto, 10m, "L-QA");
        SembradorDatosPruebas.CrearReglaAlerta(ctx, 10, activo: true);

        List<string>? destinatarios = null;
        var correoMock = new Mock<ICorreoReporteService>();
        correoMock
            .Setup(c => c.EnviarSinAdjuntoAsync(
                It.IsAny<IEnumerable<string>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<string>, string, string, CancellationToken>((para, _, _, _) => destinatarios = para.ToList())
            .Returns(Task.CompletedTask);

        var servicio = new AlertaAduaneraServiceSql(
            ctx,
            correoMock.Object,
            Options.Create(new ReportesSettings { HoraInicioAlertas = 0, CorreoPruebas = "qa@portal.test" }),
            Mock.Of<IBitacoraService>());

        // Act
        var resultado = await servicio.EjecutarAsync();

        // Assert
        Assert.Equal(new ResultadoAlertas(1, 1, 0), resultado);
        Assert.Equal(["qa@portal.test"], destinatarios);

        var alerta = await ctx.AlertaVencimientoAduaneros.SingleAsync();
        Assert.Equal("Enviada", alerta.Estado);
        Assert.Equal("PRUEBA: qa@portal.test", alerta.CorreosNotificados);
    }

    [Fact]
    public async Task EjecutarAsync_ClienteSinCorreosOErrorSmtp_RegistraEstadoErrorYBitacora()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();
        var ctx = fabrica.Contexto;
        var hoy = DateOnly.FromDateTime(HoraLocal.Ahora().Date);

        var unidad = SembradorDatosPruebas.CrearUnidadBulto(ctx);
        SembradorDatosPruebas.CrearReglaAlerta(ctx, 15, activo: true);

        // Cliente 1: sin ningún correo configurado
        var clienteSinCorreo = SembradorDatosPruebas.CrearCliente(
            ctx, "Sin Correo S.A.C.", "20400000001", portalActivo: true, correosAlerta: null);
        var prod1 = SembradorDatosPruebas.CrearProducto(ctx, clienteSinCorreo.IdCliente, unidad.IdUnidadBulto, "P-SC");
        var oi1 = SembradorDatosPruebas.CrearOrdenIngreso(ctx, clienteSinCorreo.IdCliente, unidad.IdUnidadBulto,
            "OI-AL-SC", esAduanero: true, fechaVencimientoRegimen: hoy.AddDays(6));
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oi1.IdOrdenIngreso, prod1.IdProducto, unidad.IdUnidadBulto, 15m, "L-SC");

        // Cliente 2: con correo válido, pero SMTP lanza excepción
        var clienteErrorSmtp = SembradorDatosPruebas.CrearCliente(
            ctx, "Error SMTP S.A.C.", "20400000002", portalActivo: true, correosAlerta: "destino@cliente.test");
        var prod2 = SembradorDatosPruebas.CrearProducto(ctx, clienteErrorSmtp.IdCliente, unidad.IdUnidadBulto, "P-SM");
        var oi2 = SembradorDatosPruebas.CrearOrdenIngreso(ctx, clienteErrorSmtp.IdCliente, unidad.IdUnidadBulto,
            "OI-AL-SM", esAduanero: true, fechaVencimientoRegimen: hoy.AddDays(8));
        SembradorDatosPruebas.CrearDetalleOrdenIngreso(ctx, oi2.IdOrdenIngreso, prod2.IdProducto, unidad.IdUnidadBulto, 15m, "L-SM");

        var correoMock = new Mock<ICorreoReporteService>();
        correoMock
            .Setup(c => c.EnviarSinAdjuntoAsync(
                It.IsAny<IEnumerable<string>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("SMTP no disponible"));

        var bitacoraMock = new Mock<IBitacoraService>();
        var servicio = new AlertaAduaneraServiceSql(
            ctx,
            correoMock.Object,
            Options.Create(new ReportesSettings { HoraInicioAlertas = 0, CorreoPruebas = null }),
            bitacoraMock.Object);

        // Act
        var resultado = await servicio.EjecutarAsync();

        // Assert
        Assert.Equal(new ResultadoAlertas(2, 0, 2), resultado);
        correoMock.Verify(c => c.EnviarSinAdjuntoAsync(
            It.IsAny<IEnumerable<string>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Once); // solo intentó enviar al cliente que sí tenía correo

        var alertaSinCorreo = await ctx.AlertaVencimientoAduaneros.SingleAsync(a => a.IdOrdenIngreso == oi1.IdOrdenIngreso);
        Assert.Equal("Error", alertaSinCorreo.Estado);
        Assert.Contains("no tiene correos", alertaSinCorreo.MensajeError);

        var alertaSmtp = await ctx.AlertaVencimientoAduaneros.SingleAsync(a => a.IdOrdenIngreso == oi2.IdOrdenIngreso);
        Assert.Equal("Error", alertaSmtp.Estado);
        Assert.Contains("SMTP no disponible", alertaSmtp.MensajeError);

        bitacoraMock.Verify(b => b.CrearBitacoraAsync(
            "Ejecutar Alerta Venc.Aduanero",
            "AlertaVencimientoAduanero",
            "AlertaVencimientoAduanero",
            It.IsAny<string>(),
            ResultadoBitacora.Fallido,
            It.IsAny<string>(),
            It.IsAny<int?>(),
            It.IsAny<string?>()), Times.AtLeast(2));
    }
}
