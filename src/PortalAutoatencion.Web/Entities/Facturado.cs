using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class Facturado
{
    public int IdFacturado { get; set; }

    public byte IdTipoFacturacion { get; set; }

    public byte IdTipoComprobantePago { get; set; }

    public string Serie { get; set; } = null!;

    public string Numdoc { get; set; } = null!;

    public DateOnly FechaEmision { get; set; }

    public int IdCliente { get; set; }

    public string Direccion { get; set; } = null!;

    public short IdMoneda { get; set; }

    public decimal TipoCambio { get; set; }

    public DateOnly FechaVencimiento { get; set; }

    public byte IdCondicionPago { get; set; }

    public decimal DctoItems { get; set; }

    public decimal DctoPorc { get; set; }

    public decimal DctoTotal { get; set; }

    public decimal Exonerado { get; set; }

    public decimal Inafecto { get; set; }

    public decimal Gravado { get; set; }

    public decimal PorcIgv { get; set; }

    public decimal MontoIgv { get; set; }

    public decimal Anticipo { get; set; }

    public bool IsAnticipo { get; set; }

    public bool IsAnticipoAplicado { get; set; }

    public decimal OtrosCargos { get; set; }

    public decimal Gratuito { get; set; }

    public decimal Total { get; set; }

    public decimal Cobrado { get; set; }

    public decimal Saldo { get; set; }

    public string Observacion { get; set; } = null!;

    public bool IsAnulado { get; set; }

    public short IdMotivoAnulComprobante { get; set; }

    public decimal ImporteDetraccion { get; set; }

    public DateOnly? FechaProgDetraccion { get; set; }

    public DateOnly? FechaPagoDetraccion { get; set; }

    public int IdContrato { get; set; }

    public string Mes { get; set; } = null!;

    public DateTime FechaReg { get; set; }

    public short IdUsuario { get; set; }

    public virtual Cliente IdClienteNavigation { get; set; } = null!;

    public virtual Moneda IdMonedaNavigation { get; set; } = null!;
}
