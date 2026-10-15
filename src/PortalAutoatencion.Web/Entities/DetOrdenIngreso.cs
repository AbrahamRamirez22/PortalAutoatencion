using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class DetOrdenIngreso
{
    public int IdDetOrdenIngreso { get; set; }

    public int IdOrdenIngreso { get; set; }

    public int IdProducto { get; set; }

    public string? Lote { get; set; }

    public DateOnly? FechaVencimiento { get; set; }

    public int CantidadBulto { get; set; }

    public virtual ICollection<DetAutorizacionRetiro> DetAutorizacionRetiros { get; set; } = new List<DetAutorizacionRetiro>();

    public virtual OrdenIngreso IdOrdenIngresoNavigation { get; set; } = null!;

    public virtual Producto IdProductoNavigation { get; set; } = null!;
}
