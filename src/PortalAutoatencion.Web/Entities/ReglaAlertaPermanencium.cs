using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class ReglaAlertaPermanencium
{
    public int IdRegla { get; set; }

    public int DiasAnticipacion { get; set; }

    public bool IsActivo { get; set; }

    public DateTime FechaRegistro { get; set; }

    public virtual ICollection<AlertaVencimientoAduanero> AlertaVencimientoAduaneros { get; set; } = new List<AlertaVencimientoAduanero>();
}
