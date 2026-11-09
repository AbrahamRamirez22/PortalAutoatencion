using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class FranjaHorarium
{
    public int IdFranjaHoraria { get; set; }

    public byte DiaSemana { get; set; }

    public TimeOnly HoraInicio { get; set; }

    public TimeOnly HoraFin { get; set; }

    public int Capacidad { get; set; }

    public virtual ICollection<Citum> Cita { get; set; } = new List<Citum>();

    public virtual ICollection<ExcepcionFranjaHorarium> ExcepcionFranjaHoraria { get; set; } = new List<ExcepcionFranjaHorarium>();
}
