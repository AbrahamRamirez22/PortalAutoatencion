using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class DetAutorizacionRetiro
{
    public int IdDetAutorizacionRetiro { get; set; }

    public int IdAutorizacionRetiro { get; set; }

    public int IdDetOrdenIngreso { get; set; }

    public int CantidadBultos { get; set; }

    public string? SerieGuia { get; set; }

    public string? NumeroGuia { get; set; }

    public virtual ICollection<DetConstanciaEntrega> DetConstanciaEntregas { get; set; } = new List<DetConstanciaEntrega>();

    public virtual AutorizacionRetiro IdAutorizacionRetiroNavigation { get; set; } = null!;

    public virtual DetOrdenIngreso IdDetOrdenIngresoNavigation { get; set; } = null!;
}
