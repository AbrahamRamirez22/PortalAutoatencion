using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class Moneda
{
    public short IdMoneda { get; set; }

    public string NombreMoneda { get; set; } = null!;

    public string CodigoMoneda { get; set; } = null!;

    public string SimboloMoneda { get; set; } = null!;

    public virtual ICollection<Facturado> Facturados { get; set; } = new List<Facturado>();
}
