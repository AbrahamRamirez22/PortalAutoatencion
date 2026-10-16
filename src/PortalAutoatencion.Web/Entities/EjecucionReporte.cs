using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class EjecucionReporte
{
    public int IdEjecucionReporte { get; set; }

    public int IdReporteProgramado { get; set; }

    public DateTime FechaLimite { get; set; }

    public DateTime? FechaEnvio { get; set; }

    public string Estado { get; set; } = null!;

    public bool? IsPlazoCumplido { get; set; }

    public string? RutaArchivo { get; set; }

    public string? MensajeError { get; set; }

    public virtual ReporteProgramado IdReporteProgramadoNavigation { get; set; } = null!;
}
