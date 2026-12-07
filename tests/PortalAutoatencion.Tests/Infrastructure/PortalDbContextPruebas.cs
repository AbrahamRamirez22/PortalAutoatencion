// ============================================================
// PortalDbContextPruebas
// Subclase de PortalDbContext exclusiva para pruebas con SQLite
// en memoria. Adapta metadatos propios de SQL Server sin alterar
// el contexto de producción.
// ============================================================

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PortalAutoatencion.Web.Data;

namespace PortalAutoatencion.Tests.Infraestructura;

public class PortalDbContextPruebas : PortalDbContext
{
    public PortalDbContextPruebas(DbContextOptions<PortalDbContext> opciones)
        : base(opciones)
    {
    }

    protected override void OnModelCreating(ModelBuilder constructorModelo)
    {
        base.OnModelCreating(constructorModelo);

        if (!Database.IsSqlite())
            return;

        var conversorDecimalADoble = new ValueConverter<decimal, double>(
            valor => (double)valor,
            valor => (decimal)valor);

        var conversorDecimalNuloADoble = new ValueConverter<decimal?, double?>(
            valor => valor.HasValue ? (double)valor.Value : null,
            valor => valor.HasValue ? (decimal)valor.Value : null);

        foreach (var entidad in constructorModelo.Model.GetEntityTypes())
        {
            // Ignorar vistas de SQL Server (ej. vw_ExistenciasPorLote)
            if (entidad.GetViewName() is not null)
                continue;

            foreach (var propiedad in entidad.GetProperties())
            {
                // 1. Reemplazar sysutcdatetime() de SQL Server por CURRENT_TIMESTAMP de SQLite
                var valorPorDefectoSql = propiedad.GetDefaultValueSql();
                if (!string.IsNullOrEmpty(valorPorDefectoSql) &&
                    valorPorDefectoSql.Contains("sysutcdatetime", StringComparison.OrdinalIgnoreCase))
                {
                    propiedad.SetDefaultValueSql("CURRENT_TIMESTAMP");
                }

                // 2. Limpiar columnas calculadas con T-SQL (Citum.Codigo y EjecucionReporte.IsPlazoCumplido)
                if (!string.IsNullOrEmpty(propiedad.GetComputedColumnSql()))
                {
                    propiedad.SetComputedColumnSql(null);
                    propiedad.SetIsStored(null);
                    propiedad.ValueGenerated = ValueGenerated.Never;
                }

                // 3. Adaptar RowVer para que SQLite inserte un valor binario por defecto cuando llegue nulo
                if (propiedad.IsConcurrencyToken &&
                    propiedad.ValueGenerated == ValueGenerated.OnAddOrUpdate &&
                    propiedad.ClrType == typeof(byte[]))
                {
                    propiedad.ValueGenerated = ValueGenerated.OnAdd;
                    propiedad.IsConcurrencyToken = false;
                    propiedad.SetDefaultValueSql("X'01'");
                }

                // 4. Convertir decimal a double para habilitar Sum() en consultas LINQ sobre SQLite
                if (propiedad.ClrType == typeof(decimal))
                {
                    propiedad.SetValueConverter(conversorDecimalADoble);
                }
                else if (propiedad.ClrType == typeof(decimal?))
                {
                    propiedad.SetValueConverter(conversorDecimalNuloADoble);
                }
            }
        }
    }
}