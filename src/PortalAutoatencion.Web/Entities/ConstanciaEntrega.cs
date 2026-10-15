using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class ConstanciaEntrega
{
    public int IdConstanciaEntrega { get; set; }

    public int IdAutorizacionRetiro { get; set; }

    public string Correlativo { get; set; } = null!;

    public DateTime FechaConstancia { get; set; }

    public virtual ICollection<DetConstanciaEntrega> DetConstanciaEntregas { get; set; } = new List<DetConstanciaEntrega>();

    public virtual AutorizacionRetiro IdAutorizacionRetiroNavigation { get; set; } = null!;
}
