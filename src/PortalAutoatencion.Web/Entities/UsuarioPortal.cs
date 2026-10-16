using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class UsuarioPortal
{
    public int IdUsuarioPortal { get; set; }

    public int? IdCliente { get; set; }

    public string Perfil { get; set; } = null!;

    public string Nombres { get; set; } = null!;

    public string Apellidos { get; set; } = null!;

    public string Correo { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public int IntentosFallidos { get; set; }

    public DateTime? BloqueadoHasta { get; set; }

    public bool RequiereCambioPassword { get; set; }

    public byte[]? TokenRecuperacionHash { get; set; }

    public DateTime? TokenExpiracion { get; set; }

    public bool IsActivo { get; set; }

    public DateTime FechaRegistro { get; set; }

    public DateTime? UltimoAcceso { get; set; }

    public virtual ICollection<Bitacora> Bitacoras { get; set; } = new List<Bitacora>();

    public virtual ICollection<Cita> CitumIdUsuarioRegistroNavigations { get; set; } = new List<Cita>();

    public virtual ICollection<Cita> CitumIdUsuarioRevisaNavigations { get; set; } = new List<Cita>();

    public virtual ICollection<ExcepcionFranjaHoraria> ExcepcionFranjaHoraria { get; set; } = new List<ExcepcionFranjaHoraria>();

    public virtual Cliente? IdClienteNavigation { get; set; }

    public virtual ICollection<SolicitudConsultaTradicional> SolicitudConsultaTradicionals { get; set; } = new List<SolicitudConsultaTradicional>();
}
