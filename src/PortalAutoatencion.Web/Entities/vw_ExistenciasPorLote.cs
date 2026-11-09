using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class vw_ExistenciasPorLote
{
    public int IdCliente { get; set; }

    public int IdDetOrdenIngreso { get; set; }

    public int IdOrdenIngreso { get; set; }

    public int IdProducto { get; set; }

    public string Lote { get; set; } = null!;

    public DateOnly? FechaVencimiento { get; set; }

    public bool IsAduanero { get; set; }

    public DateOnly? FechaVencimientoRegimen { get; set; }

    public decimal Ingresado { get; set; }

    public decimal Entregado { get; set; }

    public decimal? Saldo { get; set; }
}
