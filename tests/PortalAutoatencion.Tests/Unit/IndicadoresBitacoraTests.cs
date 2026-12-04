// ============================================================
// IndicadoresBitacoraTests
// PU-13 · Resumen de la bitácora de auditoría
// Trazabilidad: Módulo 3.13 Bitácora · trazabilidad de accesos
//               (Exitoso / Fallido por usuario)
// Prueba BitacoraViewModel: cuenta los registros exitosos y
// fallidos, y los usuarios distintos que aparecen.
// También ResultadoBitacora.Nombre (lo que ve la pantalla).
// ============================================================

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
}
