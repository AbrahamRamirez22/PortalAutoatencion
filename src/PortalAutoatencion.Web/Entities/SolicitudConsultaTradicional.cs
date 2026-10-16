using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class SolicitudConsultaTradicional
{
    public int IdSolicitudConsultaTradicional { get; set; }

    public int IdCliente { get; set; }

    public int IdUsuarioRegistro { get; set; }

    public DateTime FechaSolicitud { get; set; }

    public string Canal { get; set; } = null!;

    public string TipoConsulta { get; set; } = null!;

    public DateTime FechaRegistro { get; set; }

    public virtual Cliente IdClienteNavigation { get; set; } = null!;

    public virtual UsuarioPortal IdUsuarioRegistroNavigation { get; set; } = null!;
}
