using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class VwExistenciasPorLote
{
    public int IdCliente { get; set; }

    public int IdDetOrdenIngreso { get; set; }

    public int IdOrdenIngreso { get; set; }

    public int IdProducto { get; set; }

    public string? Lote { get; set; }

    public DateOnly? FechaVencimiento { get; set; }

    public bool IsAduanero { get; set; }

    public DateOnly? FechaVencimientoRegimen { get; set; }

    public int Ingresado { get; set; }

    public int Entregado { get; set; }

    public int? Saldo { get; set; }
}
