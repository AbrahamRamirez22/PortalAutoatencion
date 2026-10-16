using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class DetConstanciaEntrega
{
    public int IdDetConstanciaEntrega { get; set; }

    public int IdConstanciaEntrega { get; set; }

    public int IdDetAutorizacionRetiro { get; set; }

    public int CantidadBultos { get; set; }

    public virtual ConstanciaEntrega IdConstanciaEntregaNavigation { get; set; } = null!;

    public virtual DetAutorizacionRetiro IdDetAutorizacionRetiroNavigation { get; set; } = null!;
}
