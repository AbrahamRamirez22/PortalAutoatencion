using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class AutorizacionRetiro
{
    public int IdAutorizacionRetiro { get; set; }

    public int IdCliente { get; set; }

    public string Correlativo { get; set; } = null!;

    public DateTime FechaAutorizacion { get; set; }

    public virtual ICollection<ConstanciaEntrega> ConstanciaEntregas { get; set; } = new List<ConstanciaEntrega>();

    public virtual ICollection<DetAutorizacionRetiro> DetAutorizacionRetiros { get; set; } = new List<DetAutorizacionRetiro>();

    public virtual Cliente IdClienteNavigation { get; set; } = null!;
}
