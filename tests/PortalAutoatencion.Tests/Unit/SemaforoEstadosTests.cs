// ============================================================
// SemaforoEstadosTests
// PU-23 · Colores de estado consistentes en todo el portal
// Trazabilidad: interfaz (front) · CU01, CU04, CU05, CU06–CU07
// Prueba que cada estado use la clase CSS del semáforo correcto:
//   verde   (estado-en-plazo)   → todo bien: En plazo, Pagada, Entregado, Atendida
//   ámbar   (estado-por-vencer) → falta algo: Por vencer, Pendiente
//   rojo    (estado-vencido)    → problema: Vencido, Vencida, Rechazada, No asistió
//   gris    (estado-cerrado)    → ya no aplica: Nacionalizado, Cancelada
// Así el cliente lee el mismo color con el mismo significado en
// existencias, facturas, despachos y citas.
// ============================================================

using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Citas;
using PortalAutoatencion.Web.Models.Despachos;
using PortalAutoatencion.Web.Models.Facturas;

namespace PortalAutoatencion.Tests.Unit;

public class SemaforoEstadosTests
{
    private const string Verde = "estado-en-plazo";
    private const string Ambar = "estado-por-vencer";
    private const string Rojo = "estado-vencido";
    private const string Gris = "estado-cerrado";

    [Theory]
    [InlineData(EstadoAduanero.EnPlazo, Verde)]
    [InlineData(EstadoAduanero.PorVencer, Ambar)]
    [InlineData(EstadoAduanero.Vencido, Rojo)]
    [InlineData(EstadoAduanero.Nacionalizado, Gris)]
    public void Aduanero_Estado_UsaColorCorrecto(string estado, string esperado)
        => Assert.Equal(esperado, EstadoAduanero.ClaseCss(estado));

    [Theory]
    [InlineData(EstadoFactura.Pagada, Verde)]
    [InlineData(EstadoFactura.Pendiente, Ambar)]
    [InlineData(EstadoFactura.Vencida, Rojo)]
    public void Factura_Estado_UsaColorCorrecto(string estado, string esperado)
        => Assert.Equal(esperado, EstadoFactura.ClaseCss(estado));

    [Theory]
    [InlineData(EstadoDespacho.Entregado, Verde)]
    [InlineData(EstadoDespacho.Pendiente, Ambar)]
    public void Despacho_Estado_UsaColorCorrecto(string estado, string esperado)
        => Assert.Equal(esperado, EstadoDespacho.ClaseCss(estado));

    [Theory]
    [InlineData(EstadoCita.Atendida, Verde)]
    [InlineData(EstadoCita.Pendiente, Ambar)]
    [InlineData(EstadoCita.Rechazada, Rojo)]
    [InlineData(EstadoCita.NoAsistio, Rojo)]
    [InlineData(EstadoCita.Cancelada, Gris)]
    public void Cita_Estado_UsaColorCorrecto(string estado, string esperado)
        => Assert.Equal(esperado, EstadoCita.ClaseCss(estado));

    [Theory]
    [InlineData(EstadoCita.NoAsistio, "No asistió")]   // se muestra con tilde y espacio
    [InlineData(EstadoCita.Aprobada, "Aprobada")]
    public void Cita_Estado_NombreDePantalla(string estado, string esperado)
        => Assert.Equal(esperado, EstadoCita.Nombre(estado));
}
