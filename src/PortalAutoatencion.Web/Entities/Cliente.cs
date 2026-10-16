using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class Cliente
{
    public int IdCliente { get; set; }

    public string NombreCliente { get; set; } = null!;

    public string Ruc { get; set; } = null!;

    public bool IsPortalActivo { get; set; }

    public string? CorreosAlertaAduana { get; set; }

    public virtual ICollection<AutorizacionRetiro> AutorizacionRetiros { get; set; } = new List<AutorizacionRetiro>();

    public virtual ICollection<Cita> Cita { get; set; } = new List<Cita>();

    public virtual ICollection<Facturado> Facturados { get; set; } = new List<Facturado>();

    public virtual ICollection<OrdenIngreso> OrdenIngresos { get; set; } = new List<OrdenIngreso>();

    public virtual ICollection<Producto> Productos { get; set; } = new List<Producto>();

    public virtual ICollection<ReporteProgramado> ReporteProgramados { get; set; } = new List<ReporteProgramado>();

    public virtual ICollection<SolicitudConsultaTradicional> SolicitudConsultaTradicionals { get; set; } = new List<SolicitudConsultaTradicional>();

    public virtual ICollection<UsuarioPortal> UsuarioPortals { get; set; } = new List<UsuarioPortal>();
}
