using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class Facturado
{
    public int IdFacturado { get; set; }

    public int IdCliente { get; set; }

    public string SerieDoc { get; set; } = null!;

    public string NumDoc { get; set; } = null!;

    public DateOnly FechaEmision { get; set; }

    public DateOnly FechaVencimiento { get; set; }

    public string Moneda { get; set; } = null!;

    public decimal Gravado { get; set; }

    public decimal MontoIgv { get; set; }

    public decimal Total { get; set; }

    public decimal Cobrado { get; set; }

    public decimal Saldo { get; set; }

    public virtual Cliente IdClienteNavigation { get; set; } = null!;
}
