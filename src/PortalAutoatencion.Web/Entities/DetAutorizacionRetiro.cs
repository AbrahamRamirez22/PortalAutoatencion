using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class DetAutorizacionRetiro
{
    public int IdDetAutorizacionRetiro { get; set; }

    public int IdAutorizacionRetiro { get; set; }

    public int IdDetOrdenIngreso { get; set; }

    public string SerieGuia { get; set; } = null!;

    public string NumeroGuia { get; set; } = null!;

    public decimal CantidadBulto { get; set; }

    public decimal CantidadDispBultoConstEnt { get; set; }

    public decimal CantidadComercial { get; set; }

    public decimal CantidadDispComConstEnt { get; set; }

    public decimal CantidadFisica { get; set; }

    public decimal CantidadDispFisConstEnt { get; set; }

    public decimal PesoBruto { get; set; }

    public decimal Fob { get; set; }

    public decimal Flete { get; set; }

    public decimal Seguro { get; set; }

    public decimal Cif { get; set; }

    public decimal PesoNeto { get; set; }

    public virtual ICollection<DetConstanciaEntrega> DetConstanciaEntregas { get; set; } = new List<DetConstanciaEntrega>();

    public virtual AutorizacionRetiro IdAutorizacionRetiroNavigation { get; set; } = null!;

    public virtual DetOrdenIngreso IdDetOrdenIngresoNavigation { get; set; } = null!;
}
