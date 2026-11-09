using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class DetOrdenIngreso
{
    public int IdDetOrdenIngreso { get; set; }

    public int IdOrdenIngreso { get; set; }

    public short IdNave { get; set; }

    public short IdZona { get; set; }

    public int IdProducto { get; set; }

    public string DescripcionProducto1 { get; set; } = null!;

    public string DescripcionProducto2 { get; set; } = null!;

    public string DescripcionProducto3 { get; set; } = null!;

    public string DescripcionProducto4 { get; set; } = null!;

    public string DescripcionProducto5 { get; set; } = null!;

    public DateOnly? FechaVencimiento { get; set; }

    public short IdUnidadBulto { get; set; }

    public decimal CantidadBulto { get; set; }

    public decimal CantidadDispBultoGuia { get; set; }

    public decimal CantidadDispBultoAutRet { get; set; }

    public short IdUnidadComercial { get; set; }

    public decimal CantidadComercial { get; set; }

    public decimal CantidadDispComGuia { get; set; }

    public decimal CantidadDispComAutRet { get; set; }

    public short IdUnidadFisica { get; set; }

    public decimal CantidadFisica { get; set; }

    public decimal CantidadDispFisGuia { get; set; }

    public decimal CantidadDispFisAutRet { get; set; }

    public decimal PesoBruto { get; set; }

    public decimal PesoBrutoDispAutRet { get; set; }

    public decimal PesoNeto { get; set; }

    public decimal Fob { get; set; }

    public decimal FobDispAutRet { get; set; }

    public decimal Flete { get; set; }

    public decimal FleteDispAutRet { get; set; }

    public decimal Seguro { get; set; }

    public decimal SeguroDispAutRet { get; set; }

    public decimal Cif { get; set; }

    public decimal CifDispAutRet { get; set; }

    public byte IdTipoMercaderia { get; set; }

    public string SeriePoliza { get; set; } = null!;

    public string FacturaComercial { get; set; } = null!;

    public DateOnly? FechaFacturaComercial { get; set; }

    public string NumDocTransporte { get; set; } = null!;

    public string PartidaArancelaria { get; set; } = null!;

    public bool IsDesglose { get; set; }

    public decimal PesoNetoDispAutRet { get; set; }

    public bool IsMalEstado { get; set; }

    public string Lote { get; set; } = null!;

    public virtual ICollection<DetAutorizacionRetiro> DetAutorizacionRetiros { get; set; } = new List<DetAutorizacionRetiro>();

    public virtual OrdenIngreso IdOrdenIngresoNavigation { get; set; } = null!;

    public virtual Producto IdProductoNavigation { get; set; } = null!;

    public virtual UnidadBulto IdUnidadBultoNavigation { get; set; } = null!;
}
