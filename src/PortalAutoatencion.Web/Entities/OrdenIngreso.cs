using System;
using System.Collections.Generic;

namespace PortalAutoatencion.Web.Entities;

public partial class OrdenIngreso
{
    public int IdOrdenIngreso { get; set; }

    public bool IsCerrada { get; set; }

    public string Correlativo { get; set; } = null!;

    public string Ano { get; set; } = null!;

    public DateTime FechaIngreso { get; set; }

    public bool IsAduanero { get; set; }

    public short IdNave { get; set; }

    public int IdCliente { get; set; }

    public string DescripcionMercaderia { get; set; } = null!;

    public decimal CantidadBultos { get; set; }

    public short IdUnidadBulto { get; set; }

    public decimal PesoBruto { get; set; }

    public decimal PesoNeto { get; set; }

    public decimal TotalFob { get; set; }

    public decimal TotalFlete { get; set; }

    public decimal TotalSeguro { get; set; }

    public decimal TotalCif { get; set; }

    public string NumeroDocumentoRef { get; set; } = null!;

    public short IdAgenciaAduanera { get; set; }

    public string NumeroOrdenAgenciaAduanera { get; set; } = null!;

    public decimal AreaOcupada { get; set; }

    public decimal AreaKardex { get; set; }

    public bool IsAreaFija { get; set; }

    public byte IdTipoIngreso { get; set; }

    public string Observacion { get; set; } = null!;

    public short IdPais { get; set; }

    public string Dua { get; set; } = null!;

    public string DuaNacionalizacionResu { get; set; } = null!;

    public DateOnly FechaNumeracionDua { get; set; }

    public short PlazoRegimen { get; set; }

    public DateOnly? FechaVencimientoRegimen { get; set; }

    public byte IdTipoTransporte { get; set; }

    public short IdEmpresaTransporte { get; set; }

    public string Manifiesto { get; set; } = null!;

    public string NumDocTransporte { get; set; } = null!;

    public short IdTerminalAlmacenamiento { get; set; }

    public DateTime FecReg { get; set; }

    public short IdUsuario { get; set; }

    public bool IsOrdenParaFacturar { get; set; }

    public short IdAtendidoPor { get; set; }

    public virtual ICollection<AlertaVencimientoAduanero> AlertaVencimientoAduaneros { get; set; } = new List<AlertaVencimientoAduanero>();

    public virtual ICollection<DetOrdenIngreso> DetOrdenIngresos { get; set; } = new List<DetOrdenIngreso>();

    public virtual Cliente IdClienteNavigation { get; set; } = null!;

    public virtual UnidadBulto IdUnidadBultoNavigation { get; set; } = null!;
}
