using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class Citum
{
    public int IdCita { get; set; }

    public string? Codigo { get; set; }

    public int IdCliente { get; set; }

    public int IdUsuarioRegistro { get; set; }

    public int IdFranjaHoraria { get; set; }

    public DateOnly Fecha { get; set; }

    public string TipoOperacion { get; set; } = null!;

    public string Canal { get; set; } = null!;

    public string PlacaVehiculo { get; set; } = null!;

    public string NombreConductor { get; set; } = null!;

    public string LicenciaConductor { get; set; } = null!;

    public string NombreEmpresaTransporte { get; set; } = null!;

    public string Estado { get; set; } = null!;

    public string? MotivoRechazo { get; set; }

    public int? IdUsuarioRevisa { get; set; }

    public DateTime? FechaRevision { get; set; }

    public DateTime FechaRegistro { get; set; }

    public byte[] RowVer { get; set; } = null!;

    public virtual Cliente IdClienteNavigation { get; set; } = null!;

    public virtual FranjaHorarium IdFranjaHorariaNavigation { get; set; } = null!;

    public virtual UsuarioPortal IdUsuarioRegistroNavigation { get; set; } = null!;

    public virtual UsuarioPortal? IdUsuarioRevisaNavigation { get; set; }
}
