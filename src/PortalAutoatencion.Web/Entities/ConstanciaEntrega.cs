using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class ConstanciaEntrega
{
    public int IdConstanciaEntrega { get; set; }

    public string Correlativo { get; set; } = null!;

    public DateTime FechaConstancia { get; set; }

    public int IdAutorizacionRetiro { get; set; }

    public int IdVigilancia { get; set; }

    public int IdEntregadoA { get; set; }

    public short IdResponsableDespacho { get; set; }

    public short IdTransportista { get; set; }

    public decimal AreaLiberada { get; set; }

    public string DniResponsableCliente { get; set; } = null!;

    public string ResponsableCliente { get; set; } = null!;

    public byte IdTipoRetiro { get; set; }

    public short CantidadPaletas { get; set; }

    public string Observacion { get; set; } = null!;

    public DateTime FecReg { get; set; }

    public short IdUsuario { get; set; }

    public bool IsAnulada { get; set; }

    public int IdPesado { get; set; }

    public virtual ICollection<DetConstanciaEntrega> DetConstanciaEntregas { get; set; } = new List<DetConstanciaEntrega>();

    public virtual AutorizacionRetiro IdAutorizacionRetiroNavigation { get; set; } = null!;

    public virtual Cliente IdEntregadoANavigation { get; set; } = null!;
}
