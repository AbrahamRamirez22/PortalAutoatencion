using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class OrdenIngreso
{
    public int IdOrdenIngreso { get; set; }

    public int IdCliente { get; set; }

    public DateOnly FechaIngreso { get; set; }

    public string Correlativo { get; set; } = null!;

    public int Ano { get; set; }

    public bool IsAduanero { get; set; }

    public string? DescripcionMercaderia { get; set; }

    public DateOnly? FechaVencimientoRegimen { get; set; }

    public virtual ICollection<AlertaVencimientoAduanero> AlertaVencimientoAduaneros { get; set; } = new List<AlertaVencimientoAduanero>();

    public virtual ICollection<DetOrdenIngreso> DetOrdenIngresos { get; set; } = new List<DetOrdenIngreso>();

    public virtual Cliente IdClienteNavigation { get; set; } = null!;
}
