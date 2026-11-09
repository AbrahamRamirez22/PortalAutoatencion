using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class Bitacora
{
    public long IdBitacora { get; set; }

    public int? IdUsuarioPortal { get; set; }

    public string? UsuarioIntentado { get; set; }

    public string Accion { get; set; } = null!;

    public string Modulo { get; set; } = null!;

    public string? EntidadAfectada { get; set; }

    public string? RegistroAfectadoId { get; set; }

    public string Resultado { get; set; } = null!;

    public string DireccionIP { get; set; } = null!;

    public string? UserAgent { get; set; }

    public string? Detalle { get; set; }

    public DateTime FechaHora { get; set; }

    public virtual UsuarioPortal? IdUsuarioPortalNavigation { get; set; }
}
