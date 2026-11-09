using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class AlertaVencimientoAduanero
{
    public int IdAlerta { get; set; }

    public int IdOrdenIngreso { get; set; }

    public int IdRegla { get; set; }

    public DateOnly FechaVencimiento { get; set; }

    public DateTime FechaAlerta { get; set; }

    public string Estado { get; set; } = null!;

    public string? MensajeError { get; set; }

    public string? CorreosNotificados { get; set; }

    public virtual OrdenIngreso IdOrdenIngresoNavigation { get; set; } = null!;

    public virtual ReglaAlertaPermanencium IdReglaNavigation { get; set; } = null!;
}
