// ============================================================
// PermanenciaViewModel
// Control de permanencia aduanera (OE3) para el Administrador:
// órdenes en depósito aduanero con saldo, de TODOS los clientes,
// con su plazo, las alertas enviadas por correo y el próximo aviso.
// Tablas: OrdenIngresos, AlertaVencimientoAduanero, ReglaAlertaPermanencia.
// ============================================================

namespace PortalAutoatencion.Web.Models.Permanencia;

public class PermanenciaViewModel
{
    public FiltroPermanencia Filtro { get; set; } = new();
    public List<PermanenciaItem> Items { get; set; } = [];
    public List<ClienteOpcion> Clientes { get; set; } = [];   // para el filtro

    // Resumen (sobre todas las órdenes, sin filtrar)
    public int TotalOrdenes { get; set; }
    public int PorVencer { get; set; }
    public int Vencidas { get; set; }
    public int AlertasUltimos30Dias { get; set; }

    public bool HayFiltros =>
        Filtro.IdCliente is not null || !string.IsNullOrEmpty(Filtro.Estado) || !string.IsNullOrWhiteSpace(Filtro.Buscar);
}

public class FiltroPermanencia
{
    public int? IdCliente { get; set; }
    public string? Estado { get; set; }    // En Plazo, Por Vencer, Vencido
    public string? Buscar { get; set; }    // número de orden o descripción
}

public record ClienteOpcion(int IdCliente, string Nombre);

// ------------------------------------------------------------
// Una orden en depósito aduanero con saldo
// ------------------------------------------------------------
public class PermanenciaItem
{
    public int IdOrdenIngreso { get; set; }
    public string NumeroOrdenIngreso { get; set; } = "";
    public int IdCliente { get; set; }
    public string Cliente { get; set; } = "";
    public string? Descripcion { get; set; }
    public DateTime FechaIngreso { get; set; }
    public decimal SaldoBultos { get; set; }
    public DateTime FechaVencimientoRegimen { get; set; }
    public List<AlertaEnviada> Alertas { get; set; } = [];   // historial, la más reciente primero

    // Próximo aviso según las reglas activas (null si ya no queda ninguno)
    public DateTime? FechaProximoAviso { get; set; }
    public int? DiasProximoAviso { get; set; }

    // Calculados
    public int DiasRestantes => (FechaVencimientoRegimen.Date - DateTime.Today).Days;
    public string Estado => EstadoAduanero.SegunDias(DiasRestantes);
}

// Una alerta enviada al cliente (AlertaVencimientoAduanero)
public class AlertaEnviada
{
    public DateTime FechaAlerta { get; set; }
    public int DiasRegla { get; set; }              // umbral de la regla: 30, 15, 7...
    public string Estado { get; set; } = "";        // Enviada, Fallida
    public string? Correos { get; set; }            // separados por ;
}
