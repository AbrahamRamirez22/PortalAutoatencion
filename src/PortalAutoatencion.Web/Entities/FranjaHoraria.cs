using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class FranjaHoraria
{
    public int IdFranjaHoraria { get; set; }

    public byte DiaSemana { get; set; }

    public TimeOnly HoraInicio { get; set; }

    public TimeOnly HoraFin { get; set; }

    public int Capacidad { get; set; }

    public virtual ICollection<Cita> Cita { get; set; } = new List<Cita>();

    public virtual ICollection<ExcepcionFranjaHoraria> ExcepcionFranjaHoraria { get; set; } = new List<ExcepcionFranjaHoraria>();
}
