using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class ReporteProgramado
{
    public int IdReporteProgramado { get; set; }

    public int IdCliente { get; set; }

    public string TipoReporte { get; set; } = null!;

    public string Frecuencia { get; set; } = null!;

    public byte DiaEjecucion { get; set; }

    public TimeOnly HoraEjecucion { get; set; }

    public int ToleranciaMinutos { get; set; }

    public string CorreosDestinatarios { get; set; } = null!;

    public bool IsActivo { get; set; }

    public DateTime FechaRegistro { get; set; }

    public virtual ICollection<EjecucionReporte> EjecucionReportes { get; set; } = new List<EjecucionReporte>();

    public virtual Cliente IdClienteNavigation { get; set; } = null!;
}
