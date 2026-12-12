// ============================================================
// FabricaPortalWeb
// Levanta el portal completo en memoria (WebApplicationFactory)
// para las pruebas de seguridad (Etapa 3).
//  - Usa los servicios Fake (no necesita SQL Server ni correo).
//  - Agrega un inicio de sesión de prueba: el perfil y el cliente
//    llegan en cabeceras; sin cabecera, la petición va sin sesión.
//  - Reemplaza el servicio de reportes y el de alertas del cron
//    por dobles (Moq) y fija una clave de cron conocida.
// ============================================================

using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Services;
using PortalAutoatencion.Web.Services.Reporte;

namespace PortalAutoatencion.Tests.Infraestructura;

public class FabricaPortalWeb : WebApplicationFactory<Program>
{
    public const string ClaveCron = "clave-cron-de-prueba-2026";

    public Mock<IEjecucionReporteService> Reportes { get; } = new();
    public Mock<IAlertaAduaneraService> Alertas { get; } = new();

    public FabricaPortalWeb()
    {
        // Program.cs lee estos valores al arrancar: datos Fake y sin correo real
        Environment.SetEnvironmentVariable("UsarBaseDatos", "false");
        Environment.SetEnvironmentVariable("Smtp__Habilitado", "false");

        Reportes.Setup(r => r.EjecutarCicloAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResultadoCiclo(0, 0, 0, 0));
        Alertas.Setup(a => a.EjecutarAsync(It.IsAny<CancellationToken>()))
               .ReturnsAsync(new ResultadoAlertas(0, 0, 0));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("UsarBaseDatos", "false");
        builder.UseSetting("Smtp:Habilitado", "false");

        builder.ConfigureTestServices(services =>
        {
            // Inicio de sesión de prueba (el login y la cookie del portal se siguen usando
            // para redirigir al login o a "Sin permiso")
            services.AddAuthentication(o => o.DefaultAuthenticateScheme = AutenticacionPrueba.Esquema)
                    .AddScheme<AuthenticationSchemeOptions, AutenticacionPrueba>(AutenticacionPrueba.Esquema, _ => { });

            // Clave del cron conocida
            services.PostConfigure<ReportesSettings>(o => o.CronKey = ClaveCron);

            // Dobles del cron
            services.RemoveAll<IEjecucionReporteService>();
            services.AddScoped(_ => Reportes.Object);
            services.RemoveAll<IAlertaAduaneraService>();
            services.AddScoped(_ => Alertas.Object);
        });
    }

    // Cliente HTTP que NO sigue redirecciones, para poder ver a dónde manda el portal
    public HttpClient CrearCliente() =>
        CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    // GET con o sin sesión (perfil null = sin sesión)
    public async Task<HttpResponseMessage> GetAsync(string ruta, string? perfil = null, int? idCliente = null)
    {
        using var cliente = CrearCliente();
        using var peticion = new HttpRequestMessage(HttpMethod.Get, ruta);
        if (perfil is not null)
        {
            peticion.Headers.Add(AutenticacionPrueba.CabeceraPerfil, perfil);
            if (idCliente is not null)
                peticion.Headers.Add(AutenticacionPrueba.CabeceraCliente, idCliente.Value.ToString());
        }
        return await cliente.SendAsync(peticion);
    }
}

// ------------------------------------------------------------
// Inicio de sesión de prueba: arma los mismos claims que
// CuentaController.Login a partir de las cabeceras.
// ------------------------------------------------------------
public class AutenticacionPrueba : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string Esquema = "Prueba";
    public const string CabeceraPerfil = "X-Prueba-Perfil";
    public const string CabeceraCliente = "X-Prueba-IdCliente";

    public AutenticacionPrueba(IOptionsMonitor<AuthenticationSchemeOptions> opciones,
                               ILoggerFactory logger, UrlEncoder encoder)
        : base(opciones, logger, encoder) { }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(CabeceraPerfil, out var valor))
            return Task.FromResult(AuthenticateResult.NoResult());   // sin sesión

        var perfil = valor.ToString();
        // Mismos usuarios que DatosPrueba: 1 = admin, 2 = almacén, 3 = cliente (Alicorp)
        var idUsuario = perfil switch
        {
            Perfiles.Administrador => "1",
            Perfiles.OperadorAlmacen => "2",
            _ => "3"
        };

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, idUsuario),
            new(ClaimTypes.Name, "Usuario de prueba"),
            new(ClaimTypes.Email, "prueba@portal.pe"),
            new(ClaimTypes.Role, perfil),
        };

        if (perfil == Perfiles.Cliente)
        {
            var idCliente = Request.Headers.TryGetValue(CabeceraCliente, out var c) ? c.ToString() : "1";
            claims.Add(new("IdCliente", idCliente));
            claims.Add(new("NombreCliente", "Cliente de prueba"));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Esquema));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Esquema)));
    }
}
