// ============================================================
// Program.cs
// Arranque del portal: servicios que usa y orden de ejecución.
// ============================================================

using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Authorization;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Services;
using PortalAutoatencion.Web.Services.Fake;
using PortalAutoatencion.Web.Services.Sql;
using Microsoft.EntityFrameworkCore;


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
});

// 1. Contexto de base de datos
builder.Services.AddDbContext<PortalDbContext>(opciones =>
    opciones.UseSqlServer(builder.Configuration.GetConnectionString("PortalDb")));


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

// Servicios de datos (versión de prueba; el backend los reemplaza aquí)
builder.Services.AddScoped<IAutenticacionService, AutenticacionServiceFake>();
builder.Services.AddScoped<IRecuperacionService, RecuperacionServiceFake>();
builder.Services.AddScoped<IEnvioCorreoService, EnvioCorreoServiceFake>();
builder.Services.AddScoped<ITableroService, TableroServiceFake>();
builder.Services.AddScoped<IExistenciaService, ExistenciaServiceFake>();
builder.Services.AddScoped<IIngresoService, IngresoServiceFake>();
builder.Services.AddScoped<IDespachoService, DespachoServiceFake>();
builder.Services.AddScoped<IFacturaService, FacturaServiceFake>();
//builder.Services.AddScoped<ICitaService, CitaServiceFake>();
builder.Services.AddScoped<ICitaService, CitaServiceSql>();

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


