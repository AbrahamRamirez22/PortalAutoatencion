// ============================================================
// Program.cs
// Arranque del portal: servicios que usa y orden de ejecución.
// ============================================================

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Models.Facturas;
using PortalAutoatencion.Web.Services;
using PortalAutoatencion.Web.Services.Fake;
using PortalAutoatencion.Web.Services.Reporte;
using PortalAutoatencion.Web.Services.Sql;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// Idioma y formato de fechas / moneda: español de Perú
var cultura = new CultureInfo("es-PE");
CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

// ------------------------------------------------------------
// 1. Servicios
// ------------------------------------------------------------

// MVC + todas las páginas exigen sesión iniciada (salvo las marcadas [AllowAnonymous])
builder.Services.AddControllersWithViews(opciones =>
{
    opciones.Filters.Add(new AuthorizeFilter());
    // Contraseña temporal: obliga a crear una propia antes de usar el portal
    opciones.Filters.Add(new PortalAutoatencion.Web.Filters.CambioPasswordObligatorioFilter());
});

// Login real: acceso a la petición (IP y navegador para la Bitácora) y cifrado de contraseñas
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Microsoft.AspNetCore.Identity.IPasswordHasher<PortalAutoatencion.Web.Entities.UsuarioPortal>,
    Microsoft.AspNetCore.Identity.PasswordHasher<PortalAutoatencion.Web.Entities.UsuarioPortal>>();

// Base de datos SQL Server (cadena "PortalDb" en appsettings.json).
// No se conecta al arrancar: solo cuando un servicio Sql la usa.
builder.Services.AddDbContext<PortalDbContext>(opciones =>
    opciones.UseSqlServer(builder.Configuration.GetConnectionString("PortalDb")));

// Interruptor en appsettings.json:
//   "UsarBaseDatos": true  → servicios Sql (BD real)
//   "UsarBaseDatos": false → servicios Fake (datos de prueba, no necesita SQL Server)
var usarBaseDatos = builder.Configuration.GetValue<bool>("UsarBaseDatos");

//Para conectar a nubefact
builder.Services.Configure<NubefactOptions>(
    builder.Configuration.GetSection("Nubefact"));
// Sesión por cookie: si no inició sesión, lo manda al login
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opciones =>
    {
        opciones.LoginPath = "/Cuenta/Login";
        opciones.LogoutPath = "/Cuenta/Salir";
        opciones.AccessDeniedPath = "/Home/SinPermiso"; // perfil sin permiso
        opciones.ExpireTimeSpan = TimeSpan.FromHours(8);
        opciones.SlidingExpiration = true;
    });

// Servicios de datos (cada uno pasa a Sql cuando su versión real esté lista)
//

//Servicios para envio de reportes programados
builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection("Smtp"));
builder.Services.Configure<ReportesSettings>(builder.Configuration.GetSection("Reportes"));
builder.Services.AddScoped<ICorreoReporteService, CorreoReporteService>();
builder.Services.AddScoped<IReporteExcelService, ReporteExcelService>();
builder.Services.AddScoped<IEjecucionReporteService, EjecucionReporteServiceSql>();

//envío de correos
//builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection("Smtp"));
if (builder.Configuration.GetValue<bool>("Smtp:Habilitado") && usarBaseDatos)
{
    builder.Services.AddScoped<IEnvioCorreoService, EnvioCorreoServiceSmtp>();
    builder.Services.AddScoped<IAlertaAduaneraService, AlertaAduaneraServiceSql>();
} else
    builder.Services.AddScoped<IEnvioCorreoService, EnvioCorreoServiceFake>();
//
if (usarBaseDatos)
{
    builder.Services.AddScoped<IAutenticacionService, AutenticacionServiceSql>();
    builder.Services.AddScoped<IRecuperacionService, RecuperacionServiceSql>();
    builder.Services.AddScoped<ICitaService, CitaServiceSql>();
    builder.Services.AddScoped<IDespachoService, DespachoServiceSql>();
    builder.Services.AddScoped<IIngresoService, IngresoServiceSql>();
    builder.Services.AddScoped<IFacturaService, FacturaServiceSql>();
    builder.Services.AddScoped<ICapacidadService, CapacidadServiceSql>();
    builder.Services.AddScoped<IReglaAlertaService, ReglaAlertaServiceSql>();
    builder.Services.AddScoped<IExistenciaService, ExistenciaServiceSql>();
    builder.Services.AddScoped<ITableroService, TableroServiceSql>();
    builder.Services.AddScoped<IPermanenciaService, PermanenciaServiceSql>();
    builder.Services.AddScoped<IUsuarioService, UsuarioServiceSql>();
    builder.Services.AddScoped<IBitacoraService, BitacoraServiceSql>();
    builder.Services.AddScoped<IConsultaTradicionalService, ConsultaTradicionalServiceSql>();
    builder.Services.AddScoped<IReporteProgramadoService, ReporteProgramadoServiceSql>();
} else
{
    builder.Services.AddScoped<IAutenticacionService, AutenticacionServiceFake>();
    builder.Services.AddScoped<IRecuperacionService, RecuperacionServiceFake>();
    builder.Services.AddScoped<ICitaService, CitaServiceFake>();
    builder.Services.AddScoped<IDespachoService, DespachoServiceFake>();
    builder.Services.AddScoped<IIngresoService, IngresoServiceFake>();
    builder.Services.AddScoped<IFacturaService, FacturaServiceFake>();
    builder.Services.AddScoped<ICapacidadService, CapacidadServiceFake>();
    builder.Services.AddScoped<IReglaAlertaService, ReglaAlertaServiceFake>();
    builder.Services.AddScoped<IExistenciaService, ExistenciaServiceFake>();
    builder.Services.AddScoped<ITableroService, TableroServiceFake>();
    builder.Services.AddScoped<IPermanenciaService, PermanenciaServiceFake>();
    builder.Services.AddScoped<IUsuarioService, UsuarioServiceFake>();
    builder.Services.AddScoped<IBitacoraService, BitacoraServiceFake>();
    builder.Services.AddScoped<IConsultaTradicionalService, ConsultaTradicionalServiceFake>();
    builder.Services.AddScoped<IReporteProgramadoService, ReporteProgramadoServiceFake>();
}

//Licencia de QuestPDF para generar PDFs ("Guardar como PDF"), con estilos propios para imprimir.
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var app = builder.Build();

// ------------------------------------------------------------
// 2. Orden de ejecución de cada petición
// ------------------------------------------------------------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Páginas propias para "no encontrado", "sin permiso", etc.
app.UseStatusCodePagesWithReExecute("/Home/Estado", "?codigo={0}");

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication(); // ¿quién es? (lee la cookie)
app.UseAuthorization();  // ¿puede entrar?

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();