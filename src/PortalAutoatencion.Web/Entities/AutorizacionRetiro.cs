using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class AutorizacionRetiro
{
    public int IdAutorizacionRetiro { get; set; }

    public string Correlativo { get; set; } = null!;

    public bool IsAduanero { get; set; }

    public int IdCliente { get; set; }

    public DateTime FechaAutorizacion { get; set; }

    public string NumDocumentoRef { get; set; } = null!;

    public int IdOrdenIngreso { get; set; }

    public string DuaNacionalizacion { get; set; } = null!;

    public string DuaNacionalizacionResu { get; set; } = null!;

    public DateOnly FechaNumeracion { get; set; }

    public decimal CantidadTotal { get; set; }

    public decimal PesoBrutoTotal { get; set; }

    public decimal Fob { get; set; }

    public decimal Flete { get; set; }

    public decimal Seguro { get; set; }

    public decimal Cif { get; set; }

    public decimal MontoLiquidado { get; set; }

    public decimal MontoGarantizado { get; set; }

    public decimal MontoCancelado { get; set; }

    public DateOnly FechaCancelacion { get; set; }

    public short IdBanco { get; set; }

    public byte Canal { get; set; }

    public DateTime FecReg { get; set; }

    public short IdUsuario { get; set; }

    public bool IsAnulada { get; set; }

    public string Observacion { get; set; } = null!;

    public bool IsDesglose { get; set; }

    public virtual ICollection<ConstanciaEntrega> ConstanciaEntregas { get; set; } = new List<ConstanciaEntrega>();

    public virtual ICollection<DetAutorizacionRetiro> DetAutorizacionRetiros { get; set; } = new List<DetAutorizacionRetiro>();

    public virtual Cliente IdClienteNavigation { get; set; } = null!;
}
