// ============================================================
// ConsultasTradicionalesTests
// PU-20 · Registro de consultas por canal tradicional
// Trazabilidad: OE2 / indicador PA (consultas que el cliente hace
//               por correo o WhatsApp en vez del portal — SCT)
// Prueba ConsultasViewModel: total, conteo por canal, ranking por
// tipo de consulta y si hay filtros; y los nombres de los tipos.
// ============================================================

using PortalAutoatencion.Web.Models.Consultas;

namespace PortalAutoatencion.Tests.Unit;

public class ConsultasTradicionalesTests
{
    private static ConsultaItem Consulta(string canal, string tipo) =>
        new() { Canal = canal, TipoConsulta = tipo, FechaSolicitud = DateTime.Today };

    [Fact]
    public void Resumen_ConsultasMixtas_CuentaPorCanalYOrdenaPorTipo()
    {
        // Arrange: 5 consultas; Existencias es la más pedida
        var modelo = new ConsultasViewModel
        {
            Items =
            [
                Consulta(CanalConsulta.Correo, TiposConsulta.Existencias),
                Consulta(CanalConsulta.WhatsApp, TiposConsulta.Existencias),
                Consulta(CanalConsulta.WhatsApp, TiposConsulta.Existencias),
                Consulta(CanalConsulta.Correo, TiposConsulta.Facturacion),
                Consulta(CanalConsulta.WhatsApp, TiposConsulta.Facturacion),
            ],
            ConteoPorCanal = new() { [CanalConsulta.Correo] = 2, [CanalConsulta.WhatsApp] = 3 }
        };

        // Act
        var porTipo = modelo.PorTipo;

        // Assert
        Assert.Equal(5, modelo.Total);
        Assert.Equal(2, modelo.PorCanal(CanalConsulta.Correo));
        Assert.Equal(3, modelo.PorCanal(CanalConsulta.WhatsApp));
        Assert.Equal(0, modelo.PorCanal("Teléfono"));          // canal sin consultas: 0, sin error
        Assert.Equal(2, porTipo.Count);
        Assert.Equal((TiposConsulta.Existencias, 3), porTipo[0]);   // la más pedida primero
        Assert.Equal((TiposConsulta.Facturacion, 2), porTipo[1]);
    }

    [Theory]
    [InlineData(null, null, null, false)]                       // sin filtros
    [InlineData(10, null, null, true)]                          // filtra por cliente
    [InlineData(null, CanalConsulta.WhatsApp, null, true)]      // filtra por canal
    [InlineData(null, null, TiposConsulta.Despachos, true)]     // filtra por tipo
    [InlineData(null, "", "", false)]                           // textos vacíos no cuentan
    public void HayFiltros_SegunFiltroElegido_IndicaSiHayFiltro(int? idCliente, string? canal, string? tipo, bool esperado)
    {
        // Arrange
        var modelo = new ConsultasViewModel
        {
            Filtro = new FiltroConsultas { IdCliente = idCliente, Canal = canal, Tipo = tipo }
        };

        // Act + Assert
        Assert.Equal(esperado, modelo.HayFiltros);
    }

    [Theory]
    [InlineData(TiposConsulta.Permanencia, "Plazo aduanero")]
    [InlineData(TiposConsulta.Facturacion, "Facturas")]
    [InlineData(TiposConsulta.EstadoCuenta, "Estado de cuenta")]
    [InlineData(TiposConsulta.Existencias, "Existencias")]   // se muestra igual
    public void NombreTipo_SegunTipo_DevuelveTextoDePantalla(string tipo, string esperado)
    {
        // Act + Assert
        Assert.Equal(esperado, TiposConsulta.Nombre(tipo));
    }
}
