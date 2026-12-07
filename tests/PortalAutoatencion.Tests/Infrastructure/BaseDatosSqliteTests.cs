// ============================================================
// BaseDatosSqliteTests
// Verifica que el esquema completo de PortalDbContext se cree
// correctamente en SQLite en memoria antes de probar servicios.
// ============================================================

namespace PortalAutoatencion.Tests.Infraestructura;

public class BaseDatosSqliteTests
{
    [Fact]
    public void CrearEsquema_BaseDatosEnMemoria_CreaTablasSinErrores()
    {
        // Arrange
        using var fabrica = new FabricaDbContextPruebas();

        // Act
        var puedeConectar = fabrica.Contexto.Database.CanConnect();
        var clientes = fabrica.Contexto.Clientes.ToList();

        // Assert
        Assert.True(puedeConectar);
        Assert.Empty(clientes);
    }
}