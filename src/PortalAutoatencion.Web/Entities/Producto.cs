using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class Producto
{
    public int IdProducto { get; set; }

    public int IdCliente { get; set; }

    public string Codigo { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    public string UnidadBulto { get; set; } = null!;

    public virtual ICollection<DetOrdenIngreso> DetOrdenIngresos { get; set; } = new List<DetOrdenIngreso>();

    public virtual Cliente IdClienteNavigation { get; set; } = null!;
}
