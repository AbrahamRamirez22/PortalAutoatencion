using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class ExcepcionFranjaHoraria
{
    public int IdExcepcion { get; set; }

    public int IdFranjaHoraria { get; set; }

    public DateOnly Fecha { get; set; }

    public int Capacidad { get; set; }

    public string Motivo { get; set; } = null!;

    public int IdUsuarioRegistro { get; set; }

    public DateTime FechaRegistro { get; set; }

    public virtual FranjaHoraria IdFranjaHorariaNavigation { get; set; } = null!;

    public virtual UsuarioPortal IdUsuarioRegistroNavigation { get; set; } = null!;
}
