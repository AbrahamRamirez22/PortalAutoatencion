using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class Producto
{
    public int IdProducto { get; set; }

    public short IdFamiliaProducto { get; set; }

    public int IdCliente { get; set; }

    public string CodigoProducto { get; set; } = null!;

    public string Descripcion1 { get; set; } = null!;

    public string Descripcion2 { get; set; } = null!;

    public string Descripcion3 { get; set; } = null!;

    public string Descripcion4 { get; set; } = null!;

    public string Descripcion5 { get; set; } = null!;

    public short IdUnidad { get; set; }

    public byte IdTipoMercaderia { get; set; }

    public virtual ICollection<DetOrdenIngreso> DetOrdenIngresos { get; set; } = new List<DetOrdenIngreso>();

    public virtual Cliente IdClienteNavigation { get; set; } = null!;

    public virtual UnidadBulto IdUnidadNavigation { get; set; } = null!;
}
