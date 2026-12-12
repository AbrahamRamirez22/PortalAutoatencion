// ============================================================
// SeguridadAutorizacionTests  ·  Etapa 3 (Seguridad)
// Pruebas de integración HTTP: se levanta el portal completo en
// memoria (FabricaPortalWeb) y se hacen peticiones reales.
//  PU-46 · Rutas privadas sin sesión → login
//  PU-47 · Permisos por perfil (matriz de autorización)
//  PU-48 · Aislamiento entre clientes (no se ve lo de otro cliente)
//  PU-49 · Clave del punto de acceso del cron
// ============================================================

using System.Net;
using Moq;
using PortalAutoatencion.Tests.Infraestructura;
using PortalAutoatencion.Web.Models;

namespace PortalAutoatencion.Tests.Integracion;

public class SeguridadAutorizacionTests : IClassFixture<FabricaPortalWeb>
{
    private readonly FabricaPortalWeb _portal;

    public SeguridadAutorizacionTests(FabricaPortalWeb portal) => _portal = portal;

    private static string Destino(HttpResponseMessage r) => r.Headers.Location?.ToString() ?? "";

    // ============================================================
    // PU-46 · Rutas privadas sin sesión
    // Trazabilidad: CU02 Iniciar sesión · RNF Seguridad (todas las
    //               páginas exigen sesión, salvo login y recuperación)
    // ============================================================
    [Theory]
    [InlineData("/")]
    [InlineData("/Existencias")]
    [InlineData("/Ingresos")]
    [InlineData("/Despachos")]
    [InlineData("/Facturas")]
    [InlineData("/EstadosCuenta")]
    [InlineData("/Citas")]
    [InlineData("/Usuarios")]
    [InlineData("/Bitacora")]
    [InlineData("/Capacidad")]
    [InlineData("/Reportes")]
    public async Task RutaPrivada_SinSesion_RedirigeAlLogin(string ruta)
    {
        // Act
        var respuesta = await _portal.GetAsync(ruta);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Contains("/Cuenta/Login", Destino(respuesta));
    }

    [Theory]
    [InlineData("/Cuenta/Login")]
    [InlineData("/Cuenta/Recuperar")]
    public async Task RutaPublica_SinSesion_SeMuestra(string ruta)
    {
        // Act
        var respuesta = await _portal.GetAsync(ruta);

        // Assert
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
    }

    // ============================================================
    // PU-47 · Permisos por perfil
    // Trazabilidad: perfiles Administrador, Operador y Cliente
    //               (CU07 solo Administrador aprueba; módulos de
    //               configuración y auditoría solo Administrador)
    // ============================================================
    [Theory]
    // Cliente: solo su mercadería, sus documentos y sus citas
    [InlineData(Perfiles.Cliente, "/Existencias", true)]
    [InlineData(Perfiles.Cliente, "/Usuarios", false)]
    [InlineData(Perfiles.Cliente, "/Bitacora", false)]
    [InlineData(Perfiles.Cliente, "/Capacidad", false)]
    [InlineData(Perfiles.Cliente, "/Consultas", false)]
    [InlineData(Perfiles.Cliente, "/Citas/Gestion", false)]
    // Operador de almacén: atiende citas, no administra
    [InlineData(Perfiles.OperadorAlmacen, "/Citas/Gestion", true)]
    [InlineData(Perfiles.OperadorAlmacen, "/Citas/Registrar", false)]
    [InlineData(Perfiles.OperadorAlmacen, "/Usuarios", false)]
    [InlineData(Perfiles.OperadorAlmacen, "/Bitacora", false)]
    [InlineData(Perfiles.OperadorAlmacen, "/ReglasAlerta", false)]
    [InlineData(Perfiles.OperadorAlmacen, "/Existencias", false)]
    // Administrador: gestiona el portal, pero no ve pantallas del cliente
    [InlineData(Perfiles.Administrador, "/Usuarios", true)]
    [InlineData(Perfiles.Administrador, "/Bitacora", true)]
    [InlineData(Perfiles.Administrador, "/Existencias", false)]
    [InlineData(Perfiles.Administrador, "/Facturas", false)]
    public async Task Ruta_SegunPerfil_PermiteONiegaAcceso(string perfil, string ruta, bool permitido)
    {
        // Act
        var respuesta = await _portal.GetAsync(ruta, perfil);

        // Assert
        if (permitido)
        {
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        }
        else
        {
            Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
            Assert.Contains("/Home/SinPermiso", Destino(respuesta));
        }
    }

    // ============================================================
    // PU-48 · Aislamiento entre clientes
    // Trazabilidad: CU03 RN02, CU04 RN02 (cada cliente ve solo lo suyo;
    //               el IdCliente sale de la sesión, nunca de la URL)
    // Datos de prueba: el despacho 3 y la orden 4 son del cliente 2.
    // ============================================================
    [Theory]
    [InlineData("/Despachos/Detalle/1", 1, HttpStatusCode.OK)]        // su propio despacho
    [InlineData("/Despachos/Detalle/3", 1, HttpStatusCode.NotFound)]  // despacho de otro cliente
    [InlineData("/Despachos/Detalle/1", 2, HttpStatusCode.NotFound)]  // al revés
    [InlineData("/Ingresos/Detalle/1", 1, HttpStatusCode.OK)]         // su propia orden
    [InlineData("/Ingresos/Detalle/4", 1, HttpStatusCode.NotFound)]   // orden de otro cliente
    [InlineData("/Ingresos/Detalle/1", 2, HttpStatusCode.NotFound)]   // al revés
    public async Task Detalle_DeOtroCliente_NoSeMuestra(string ruta, int idCliente, HttpStatusCode esperado)
    {
        // Act
        var respuesta = await _portal.GetAsync(ruta, Perfiles.Cliente, idCliente);

        // Assert
        Assert.Equal(esperado, respuesta.StatusCode);
    }

    // ============================================================
    // PU-49 · Clave del punto de acceso del cron
    // Trazabilidad: OE1 (reportes programados) · OE3 (alertas) ·
    //               el planificador externo debe enviar X-Cron-Key
    // ============================================================
    [Theory]
    [InlineData(null)]                  // sin cabecera
    [InlineData("")]                    // cabecera vacía
    [InlineData("clave-incorrecta")]    // clave equivocada
    public async Task Cron_SinClaveValida_Rechaza401YNoEjecuta(string? clave)
    {
        // Arrange
        _portal.Reportes.Invocations.Clear();
        using var cliente = _portal.CrearCliente();
        using var peticion = new HttpRequestMessage(HttpMethod.Post, "/api/cron/reportes/ejecutar");
        if (clave is not null) peticion.Headers.Add("X-Cron-Key", clave);

        // Act
        var respuesta = await cliente.SendAsync(peticion);

        // Assert: no autoriza y no corre ni reportes ni alertas
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        _portal.Reportes.Verify(r => r.EjecutarCicloAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Cron_ConClaveValida_EjecutaReportesYAlertas()
    {
        // Arrange
        _portal.Reportes.Invocations.Clear();
        _portal.Alertas.Invocations.Clear();
        using var cliente = _portal.CrearCliente();
        using var peticion = new HttpRequestMessage(HttpMethod.Post, "/api/cron/reportes/ejecutar");
        peticion.Headers.Add("X-Cron-Key", FabricaPortalWeb.ClaveCron);

        // Act
        var respuesta = await cliente.SendAsync(peticion);

        // Assert
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        _portal.Reportes.Verify(r => r.EjecutarCicloAsync(It.IsAny<CancellationToken>()), Times.Once);
        _portal.Alertas.Verify(a => a.EjecutarAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
