using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class Cliente
{
    public int IdCliente { get; set; }

    public string NombreCliente { get; set; } = null!;

    public byte IdTipoCliente { get; set; }

    public byte IdTipoDocIdentidad { get; set; }

    public string NumeroDocIdentidad { get; set; } = null!;

    public string PartidaElectrónica { get; set; } = null!;

    public string RepresentanteLegal { get; set; } = null!;

    public string DniRepresentanteLegal { get; set; } = null!;

    public short IdPais { get; set; }

    public string Telefono { get; set; } = null!;

    public string Email1 { get; set; } = null!;

    public string Email2 { get; set; } = null!;

    public string Email3 { get; set; } = null!;

    public int DiasPago { get; set; }

    public string CuentaDetraccion { get; set; } = null!;

    public string Web { get; set; } = null!;

    public string Observacion { get; set; } = null!;

    public bool IsReciboInterno { get; set; }

    public bool IsFamiliaProducto { get; set; }

    public DateTime FechaReg { get; set; }

    public short IdUsuario { get; set; }

    public string RubroEmpresarial { get; set; } = null!;

    public bool IsConDetalleSerie { get; set; }

    public decimal PorcAreaManiobra { get; set; }

    public short DiaCorteFacturacion { get; set; }

    public bool IsEmitidoOrdenServicio { get; set; }

    public string EmailSolicitarOrdenServicio { get; set; } = null!;

    public bool IsSeguroFacturado { get; set; }

    public string? CorreosAlertaAduana { get; set; }

    public bool IsPortalActivo { get; set; }

    public virtual ICollection<AutorizacionRetiro> AutorizacionRetiros { get; set; } = new List<AutorizacionRetiro>();

    public virtual ICollection<Citum> Cita { get; set; } = new List<Citum>();

    public virtual ICollection<ConstanciaEntrega> ConstanciaEntregas { get; set; } = new List<ConstanciaEntrega>();

    public virtual ICollection<Facturado> Facturados { get; set; } = new List<Facturado>();

    public virtual ICollection<OrdenIngreso> OrdenIngresos { get; set; } = new List<OrdenIngreso>();

    public virtual ICollection<Producto> Productos { get; set; } = new List<Producto>();

    public virtual ICollection<ReporteProgramado> ReporteProgramados { get; set; } = new List<ReporteProgramado>();

    public virtual ICollection<SolicitudConsultaTradicional> SolicitudConsultaTradicionals { get; set; } = new List<SolicitudConsultaTradicional>();

    public virtual ICollection<UsuarioPortal> UsuarioPortals { get; set; } = new List<UsuarioPortal>();
}
