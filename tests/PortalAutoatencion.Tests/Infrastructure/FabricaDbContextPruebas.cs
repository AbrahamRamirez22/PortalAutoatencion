// ============================================================
// FabricaDbContextPruebas
// Crea una base de datos SQLite en memoria aislada por prueba
// y cierra la conexión al finalizar.
// ============================================================

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;

namespace PortalAutoatencion.Tests.Infraestructura;

public sealed class FabricaDbContextPruebas : IDisposable
{
    private readonly SqliteConnection _conexion;

    public PortalDbContext Contexto { get; }

    public FabricaDbContextPruebas()
    {
        _conexion = new SqliteConnection("DataSource=:memory:");
        _conexion.Open();

        var opciones = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlite(_conexion)
            .Options;

        Contexto = new PortalDbContextPruebas(opciones);
        Contexto.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Contexto.Dispose();
        _conexion.Dispose();
    }
}