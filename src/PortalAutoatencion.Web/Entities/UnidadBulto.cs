using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class UnidadBulto
{
    public short IdUnidadBulto { get; set; }

    public string SiglaUnidadBulto { get; set; } = null!;

    public string NombreUnidadBulto { get; set; } = null!;

    public short IdUnidadSunat { get; set; }

    public virtual ICollection<DetOrdenIngreso> DetOrdenIngresos { get; set; } = new List<DetOrdenIngreso>();

    public virtual ICollection<OrdenIngreso> OrdenIngresos { get; set; } = new List<OrdenIngreso>();

    public virtual ICollection<Producto> Productos { get; set; } = new List<Producto>();
}
