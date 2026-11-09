using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class DetConstanciaEntrega
{
    public int IdDetConstanciaEntrega { get; set; }

    public int IdConstanciaEntrega { get; set; }

    public int IdDetAutorizacionRetiro { get; set; }

    public decimal CantidadBulto { get; set; }

    public decimal CantidadComercial { get; set; }

    public decimal CantidadFisica { get; set; }

    public short CantidadPaletas { get; set; }

    public string Observacion { get; set; } = null!;

    public decimal PesoNeto { get; set; }

    public virtual ConstanciaEntrega IdConstanciaEntregaNavigation { get; set; } = null!;

    public virtual DetAutorizacionRetiro IdDetAutorizacionRetiroNavigation { get; set; } = null!;
}
