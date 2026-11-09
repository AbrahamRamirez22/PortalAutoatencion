using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Entities;

namespace PortalAutoatencion.Web.Data;

public partial class PortalDbContext : DbContext
{
    public PortalDbContext(DbContextOptions<PortalDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AlertaVencimientoAduanero> AlertaVencimientoAduaneros { get; set; }

    public virtual DbSet<AutorizacionRetiro> AutorizacionRetiros { get; set; }

    public virtual DbSet<Bitacora> Bitacoras { get; set; }

    public virtual DbSet<Citum> Cita { get; set; }

    public virtual DbSet<Cliente> Clientes { get; set; }

    public virtual DbSet<ConstanciaEntrega> ConstanciaEntregas { get; set; }

    public virtual DbSet<DetAutorizacionRetiro> DetAutorizacionRetiros { get; set; }

    public virtual DbSet<DetConstanciaEntrega> DetConstanciaEntregas { get; set; }

    public virtual DbSet<DetOrdenIngreso> DetOrdenIngresos { get; set; }

    public virtual DbSet<EjecucionReporte> EjecucionReportes { get; set; }

    public virtual DbSet<ExcepcionFranjaHorarium> ExcepcionFranjaHoraria { get; set; }

    public virtual DbSet<Facturado> Facturados { get; set; }

    public virtual DbSet<FranjaHorarium> FranjaHoraria { get; set; }

    public virtual DbSet<Moneda> Monedas { get; set; }

    public virtual DbSet<OrdenIngreso> OrdenIngresos { get; set; }

    public virtual DbSet<Producto> Productos { get; set; }

    public virtual DbSet<ReglaAlertaPermanencium> ReglaAlertaPermanencia { get; set; }

    public virtual DbSet<ReporteProgramado> ReporteProgramados { get; set; }

    public virtual DbSet<SolicitudConsultaTradicional> SolicitudConsultaTradicionals { get; set; }

    public virtual DbSet<UnidadBulto> UnidadBultos { get; set; }

    public virtual DbSet<UsuarioPortal> UsuarioPortals { get; set; }

    public virtual DbSet<vw_ExistenciasPorLote> vw_ExistenciasPorLotes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AlertaVencimientoAduanero>(entity =>
        {
            entity.HasKey(e => e.IdAlerta).HasName("PK__AlertaVe__D2CDBC4F86969D66");

            entity.ToTable("AlertaVencimientoAduanero");

            entity.HasIndex(e => e.IdRegla, "IX_Alerta_Regla");

            entity.HasIndex(e => new { e.IdOrdenIngreso, e.IdRegla }, "UQ_Alerta_Regla").IsUnique();

            entity.Property(e => e.CorreosNotificados)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Pendiente");
            entity.Property(e => e.FechaAlerta).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.MensajeError)
                .HasMaxLength(500)
                .IsUnicode(false);

            entity.HasOne(d => d.IdOrdenIngresoNavigation).WithMany(p => p.AlertaVencimientoAduaneros)
                .HasForeignKey(d => d.IdOrdenIngreso)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Alerta_OrdenIngreso");

            entity.HasOne(d => d.IdReglaNavigation).WithMany(p => p.AlertaVencimientoAduaneros)
                .HasForeignKey(d => d.IdRegla)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Alerta_Regla");
        });

        modelBuilder.Entity<AutorizacionRetiro>(entity =>
        {
            entity.HasKey(e => e.IdAutorizacionRetiro);

            entity.HasIndex(e => new { e.IdCliente, e.FechaAutorizacion }, "IX_Autorizacion_Cliente").IsDescending(false, true);

            entity.Property(e => e.CantidadTotal).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.Cif).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.Correlativo)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.DuaNacionalizacion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.DuaNacionalizacionResu)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.FecReg).HasColumnType("datetime");
            entity.Property(e => e.FechaAutorizacion).HasColumnType("datetime");
            entity.Property(e => e.Flete).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.Fob).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.MontoCancelado).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.MontoGarantizado).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.MontoLiquidado).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.NumDocumentoRef)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Observacion)
                .HasMaxLength(250)
                .IsUnicode(false)
                .HasDefaultValue("", "DF_AutorizacionRetiros_Observacion");
            entity.Property(e => e.PesoBrutoTotal).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.Seguro).HasColumnType("decimal(12, 3)");

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.AutorizacionRetiros)
                .HasForeignKey(d => d.IdCliente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AutorizacionRetiros_Clientes");
        });

        modelBuilder.Entity<Bitacora>(entity =>
        {
            entity.HasKey(e => e.IdBitacora).HasName("PK__Bitacora__ED3A1B132A3DFD03");

            entity.ToTable("Bitacora");

            entity.HasIndex(e => new { e.Modulo, e.Accion, e.Resultado, e.FechaHora }, "IX_Bitacora_Conteo");

            entity.HasIndex(e => new { e.IdUsuarioPortal, e.FechaHora }, "IX_Bitacora_Usuario")
                .IsDescending(false, true)
                .HasFilter("([IdUsuarioPortal] IS NOT NULL)");

            entity.Property(e => e.Accion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Detalle).HasMaxLength(1000);
            entity.Property(e => e.DireccionIP)
                .HasMaxLength(45)
                .IsUnicode(false);
            entity.Property(e => e.EntidadAfectada)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.FechaHora).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Modulo)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.RegistroAfectadoId)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Resultado)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.UserAgent)
                .HasMaxLength(300)
                .IsUnicode(false);
            entity.Property(e => e.UsuarioIntentado)
                .HasMaxLength(150)
                .IsUnicode(false);

            entity.HasOne(d => d.IdUsuarioPortalNavigation).WithMany(p => p.Bitacoras)
                .HasForeignKey(d => d.IdUsuarioPortal)
                .HasConstraintName("FK_Bitacora_UsuarioPortal");
        });

        modelBuilder.Entity<Citum>(entity =>
        {
            entity.HasKey(e => e.IdCita).HasName("PK__Cita__394B02029F65E34F");

            entity.HasIndex(e => new { e.FechaRegistro, e.Canal }, "IX_Cita_Canal");

            entity.HasIndex(e => new { e.IdCliente, e.Fecha }, "IX_Cita_Cliente").IsDescending(false, true);

            entity.HasIndex(e => new { e.Fecha, e.IdFranjaHoraria, e.Estado }, "IX_Cita_Cupos");

            entity.HasIndex(e => e.IdUsuarioRegistro, "IX_Cita_UsuarioRegistro");

            entity.HasIndex(e => new { e.Fecha, e.IdFranjaHoraria, e.PlacaVehiculo }, "UX_Cita_PlacaFranja")
                .IsUnique()
                .HasFilter("([Estado] IN ('Pendiente', 'Aprobada'))");

            entity.Property(e => e.Canal)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Codigo)
                .HasMaxLength(12)
                .IsUnicode(false)
                .HasComputedColumnSql("('CIT-'+right('00000000'+CONVERT([varchar](10),[IdCita]),(8)))", true);
            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Pendiente");
            entity.Property(e => e.FechaRegistro).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.LicenciaConductor)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.MotivoRechazo)
                .HasMaxLength(250)
                .IsUnicode(false);
            entity.Property(e => e.NombreConductor)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.NombreEmpresaTransporte)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.PlacaVehiculo)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.RowVer)
                .IsRowVersion()
                .IsConcurrencyToken();
            entity.Property(e => e.TipoOperacion)
                .HasMaxLength(20)
                .IsUnicode(false);

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.Cita)
                .HasForeignKey(d => d.IdCliente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Cita_Clientes");

            entity.HasOne(d => d.IdFranjaHorariaNavigation).WithMany(p => p.Cita)
                .HasForeignKey(d => d.IdFranjaHoraria)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Cita_Franja");

            entity.HasOne(d => d.IdUsuarioRegistroNavigation).WithMany(p => p.CitumIdUsuarioRegistroNavigations)
                .HasForeignKey(d => d.IdUsuarioRegistro)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Cita_UsuarioRegistro");

            entity.HasOne(d => d.IdUsuarioRevisaNavigation).WithMany(p => p.CitumIdUsuarioRevisaNavigations)
                .HasForeignKey(d => d.IdUsuarioRevisa)
                .HasConstraintName("FK_Cita_UsuarioRevisa");
        });

        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.HasKey(e => e.IdCliente);

            entity.Property(e => e.CorreosAlertaAduana)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.CuentaDetraccion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.DniRepresentanteLegal)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Email1)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Email2)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Email3)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.EmailSolicitarOrdenServicio)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasDefaultValue("");
            entity.Property(e => e.FechaReg).HasColumnType("datetime");
            entity.Property(e => e.IsPortalActivo).HasDefaultValue(true);
            entity.Property(e => e.NombreCliente)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.NumeroDocIdentidad)
                .HasMaxLength(15)
                .IsUnicode(false);
            entity.Property(e => e.Observacion)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.PartidaElectrónica)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.PorcAreaManiobra).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.RepresentanteLegal)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.RubroEmpresarial)
                .HasMaxLength(250)
                .IsUnicode(false)
                .HasDefaultValue("", "DF_Clientes_RubroEmpresarial");
            entity.Property(e => e.Telefono)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Web)
                .HasMaxLength(50)
                .IsUnicode(false);
        });

        modelBuilder.Entity<ConstanciaEntrega>(entity =>
        {
            entity.HasKey(e => e.IdConstanciaEntrega);

            entity.HasIndex(e => e.IdAutorizacionRetiro, "IX_Constancia_Autoriz");

            entity.Property(e => e.AreaLiberada).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.Correlativo)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.DniResponsableCliente)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.FecReg).HasColumnType("datetime");
            entity.Property(e => e.FechaConstancia).HasColumnType("datetime");
            entity.Property(e => e.Observacion)
                .HasMaxLength(8000)
                .IsUnicode(false);
            entity.Property(e => e.ResponsableCliente)
                .HasMaxLength(100)
                .IsUnicode(false);

            entity.HasOne(d => d.IdAutorizacionRetiroNavigation).WithMany(p => p.ConstanciaEntregas)
                .HasForeignKey(d => d.IdAutorizacionRetiro)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ConstanciaEntregas_AutorizacionRetiros");

            entity.HasOne(d => d.IdEntregadoANavigation).WithMany(p => p.ConstanciaEntregas)
                .HasForeignKey(d => d.IdEntregadoA)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ConstanciaEntregas_Clientes");
        });

        modelBuilder.Entity<DetAutorizacionRetiro>(entity =>
        {
            entity.HasKey(e => e.IdDetAutorizacionRetiro);

            entity.HasIndex(e => e.IdAutorizacionRetiro, "IX_DetAutorizacion_Autoriz");

            entity.HasIndex(e => e.IdDetOrdenIngreso, "IX_DetAutorizacion_DetIng");

            entity.Property(e => e.CantidadBulto).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CantidadComercial).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CantidadDispBultoConstEnt).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CantidadDispComConstEnt).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CantidadDispFisConstEnt).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CantidadFisica).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.Cif).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.Flete).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.Fob).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.NumeroGuia)
                .HasMaxLength(7)
                .IsUnicode(false);
            entity.Property(e => e.PesoBruto).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.PesoNeto).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.Seguro).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.SerieGuia)
                .HasMaxLength(4)
                .IsUnicode(false);

            entity.HasOne(d => d.IdAutorizacionRetiroNavigation).WithMany(p => p.DetAutorizacionRetiros)
                .HasForeignKey(d => d.IdAutorizacionRetiro)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetAutorizacionRetiros_AutorizacionRetiros");

            entity.HasOne(d => d.IdDetOrdenIngresoNavigation).WithMany(p => p.DetAutorizacionRetiros)
                .HasForeignKey(d => d.IdDetOrdenIngreso)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetAutorizacionRetiros_DetOrdenIngresos");
        });

        modelBuilder.Entity<DetConstanciaEntrega>(entity =>
        {
            entity.HasKey(e => e.IdDetConstanciaEntrega);

            entity.HasIndex(e => e.IdConstanciaEntrega, "IX_DetConstancia_Constancia");

            entity.HasIndex(e => e.IdDetAutorizacionRetiro, "IX_DetConstancia_DetAut");

            entity.Property(e => e.CantidadBulto).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CantidadComercial).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CantidadFisica).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.Observacion)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.PesoNeto).HasColumnType("decimal(12, 3)");

            entity.HasOne(d => d.IdConstanciaEntregaNavigation).WithMany(p => p.DetConstanciaEntregas)
                .HasForeignKey(d => d.IdConstanciaEntrega)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetConstanciaEntregas_ConstanciaEntregas");

            entity.HasOne(d => d.IdDetAutorizacionRetiroNavigation).WithMany(p => p.DetConstanciaEntregas)
                .HasForeignKey(d => d.IdDetAutorizacionRetiro)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetConstanciaEntregas_DetAutorizacionRetiros");
        });

        modelBuilder.Entity<DetOrdenIngreso>(entity =>
        {
            entity.HasKey(e => e.IdDetOrdenIngreso);

            entity.HasIndex(e => e.IdOrdenIngreso, "IX_DetOrdenIngresos_Orden");

            entity.HasIndex(e => e.IdProducto, "IX_DetOrdenIngresos_Prod");

            entity.Property(e => e.CantidadBulto).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CantidadComercial).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CantidadDispBultoAutRet).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CantidadDispBultoGuia).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CantidadDispComAutRet).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CantidadDispComGuia).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CantidadDispFisAutRet).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CantidadDispFisGuia).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CantidadFisica).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.Cif).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.CifDispAutRet).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.DescripcionProducto1)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.DescripcionProducto2)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.DescripcionProducto3)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.DescripcionProducto4)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.DescripcionProducto5)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.FacturaComercial)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Flete).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.FleteDispAutRet).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.Fob).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.FobDispAutRet).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.Lote)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasDefaultValue("");
            entity.Property(e => e.NumDocTransporte)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.PartidaArancelaria)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.PesoBruto).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.PesoBrutoDispAutRet).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.PesoNeto).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.PesoNetoDispAutRet).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.Seguro).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.SeguroDispAutRet).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.SeriePoliza)
                .HasMaxLength(4)
                .IsUnicode(false);

            entity.HasOne(d => d.IdOrdenIngresoNavigation).WithMany(p => p.DetOrdenIngresos)
                .HasForeignKey(d => d.IdOrdenIngreso)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetOrdenIngresos_OrdenIngresos");

            entity.HasOne(d => d.IdProductoNavigation).WithMany(p => p.DetOrdenIngresos)
                .HasForeignKey(d => d.IdProducto)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetOrdenIngresos_Productos");

            entity.HasOne(d => d.IdUnidadBultoNavigation).WithMany(p => p.DetOrdenIngresos)
                .HasForeignKey(d => d.IdUnidadBulto)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetOrdenIngresos_UnidadBultos");
        });

        modelBuilder.Entity<EjecucionReporte>(entity =>
        {
            entity.HasKey(e => e.IdEjecucionReporte).HasName("PK__Ejecucio__B77F056512F555E4");

            entity.ToTable("EjecucionReporte");

            entity.HasIndex(e => new { e.Estado, e.FechaLimite }, "IX_EjecucionReporte_Estado");

            entity.HasIndex(e => new { e.IdReporteProgramado, e.FechaLimite }, "UQ_EjecucionReporte_Limite").IsUnique();

            entity.Property(e => e.Estado)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("Pendiente");
            entity.Property(e => e.IsPlazoCumplido).HasComputedColumnSql("(CONVERT([bit],case when [FechaEnvio] IS NOT NULL AND [FechaEnvio]<=[FechaLimite] then (1) else (0) end))", true);
            entity.Property(e => e.MensajeError)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.RutaArchivo)
                .HasMaxLength(255)
                .IsUnicode(false);

            entity.HasOne(d => d.IdReporteProgramadoNavigation).WithMany(p => p.EjecucionReportes)
                .HasForeignKey(d => d.IdReporteProgramado)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EjecucionReporte_Reporte");
        });

        modelBuilder.Entity<ExcepcionFranjaHorarium>(entity =>
        {
            entity.HasKey(e => e.IdExcepcion).HasName("PK__Excepcio__6A74411532FC4541");

            entity.HasIndex(e => e.IdUsuarioRegistro, "IX_ExcepcionFranja_Usuario");

            entity.HasIndex(e => new { e.IdFranjaHoraria, e.Fecha }, "UQ_ExcepcionFranja_Fecha").IsUnique();

            entity.Property(e => e.FechaRegistro).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Motivo)
                .HasMaxLength(200)
                .IsUnicode(false);

            entity.HasOne(d => d.IdFranjaHorariaNavigation).WithMany(p => p.ExcepcionFranjaHoraria)
                .HasForeignKey(d => d.IdFranjaHoraria)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ExcepcionFranja_Franja");

            entity.HasOne(d => d.IdUsuarioRegistroNavigation).WithMany(p => p.ExcepcionFranjaHoraria)
                .HasForeignKey(d => d.IdUsuarioRegistro)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ExcepcionFranja_Usuario");
        });

        modelBuilder.Entity<Facturado>(entity =>
        {
            entity.HasKey(e => e.IdFacturado);

            entity.HasIndex(e => new { e.IdCliente, e.FechaEmision }, "IX_Facturados_Cliente").IsDescending(false, true);

            entity.HasIndex(e => new { e.Serie, e.Numdoc }, "UQ_Facturados_Documento").IsUnique();

            entity.Property(e => e.Anticipo).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.Cobrado).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.DctoItems).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.DctoPorc).HasColumnType("decimal(6, 2)");
            entity.Property(e => e.DctoTotal).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.Direccion)
                .HasMaxLength(254)
                .IsUnicode(false);
            entity.Property(e => e.Exonerado).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.FechaReg).HasColumnType("datetime");
            entity.Property(e => e.Gratuito).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.Gravado).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.ImporteDetraccion).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.Inafecto).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.Mes)
                .HasMaxLength(6)
                .IsUnicode(false);
            entity.Property(e => e.MontoIgv).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.Numdoc)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.Observacion)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.OtrosCargos).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.PorcIgv).HasColumnType("decimal(6, 2)");
            entity.Property(e => e.Saldo).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.Serie)
                .HasMaxLength(4)
                .IsUnicode(false);
            entity.Property(e => e.TipoCambio).HasColumnType("decimal(10, 3)");
            entity.Property(e => e.Total).HasColumnType("decimal(12, 2)");

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.Facturados)
                .HasForeignKey(d => d.IdCliente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Facturados_Clientes");

            entity.HasOne(d => d.IdMonedaNavigation).WithMany(p => p.Facturados)
                .HasForeignKey(d => d.IdMoneda)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Facturados_Monedas");
        });

        modelBuilder.Entity<FranjaHorarium>(entity =>
        {
            entity.HasKey(e => e.IdFranjaHoraria).HasName("PK__FranjaHo__086EB4DCA7B7CF91");

            entity.HasIndex(e => new { e.DiaSemana, e.HoraInicio, e.HoraFin }, "UQ_FranjaHoraria_Horario").IsUnique();

            entity.Property(e => e.HoraFin).HasPrecision(0);
            entity.Property(e => e.HoraInicio).HasPrecision(0);
        });

        modelBuilder.Entity<Moneda>(entity =>
        {
            entity.HasKey(e => e.IdMoneda);

            entity.Property(e => e.CodigoMoneda)
                .HasMaxLength(3)
                .IsUnicode(false);
            entity.Property(e => e.NombreMoneda)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.SimboloMoneda)
                .HasMaxLength(3)
                .IsUnicode(false);
        });

        modelBuilder.Entity<OrdenIngreso>(entity =>
        {
            entity.HasKey(e => e.IdOrdenIngreso);

            entity.HasIndex(e => e.FechaVencimientoRegimen, "IX_OrdenIngresos_Aduanero").HasFilter("([IsAduanero]=(1) AND [FechaVencimientoRegimen] IS NOT NULL)");

            entity.HasIndex(e => new { e.IdCliente, e.FechaIngreso }, "IX_OrdenIngresos_Cliente").IsDescending(false, true);

            entity.Property(e => e.Ano)
                .HasMaxLength(4)
                .IsUnicode(false);
            entity.Property(e => e.AreaKardex).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.AreaOcupada).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.CantidadBultos).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.Correlativo)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.DescripcionMercaderia)
                .HasMaxLength(8000)
                .IsUnicode(false);
            entity.Property(e => e.Dua)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.DuaNacionalizacionResu)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.FecReg).HasColumnType("datetime");
            entity.Property(e => e.FechaIngreso).HasColumnType("datetime");
            entity.Property(e => e.Manifiesto)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.NumDocTransporte)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.NumeroDocumentoRef)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.NumeroOrdenAgenciaAduanera)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Observacion)
                .HasMaxLength(8000)
                .IsUnicode(false);
            entity.Property(e => e.PesoBruto).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.PesoNeto).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.TotalCif).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.TotalFlete).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.TotalFob).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.TotalSeguro).HasColumnType("decimal(12, 3)");

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.OrdenIngresos)
                .HasForeignKey(d => d.IdCliente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OrdenIngresos_Clientes");

            entity.HasOne(d => d.IdUnidadBultoNavigation).WithMany(p => p.OrdenIngresos)
                .HasForeignKey(d => d.IdUnidadBulto)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OrdenIngresos_UnidadBultos");
        });

        modelBuilder.Entity<Producto>(entity =>
        {
            entity.HasKey(e => e.IdProducto);

            entity.Property(e => e.CodigoProducto)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Descripcion1)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Descripcion2)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Descripcion3)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Descripcion4)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.Descripcion5)
                .HasMaxLength(500)
                .IsUnicode(false);

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.Productos)
                .HasForeignKey(d => d.IdCliente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Productos_Clientes");

            entity.HasOne(d => d.IdUnidadNavigation).WithMany(p => p.Productos)
                .HasForeignKey(d => d.IdUnidad)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Productos_UnidadBultos");
        });

        modelBuilder.Entity<ReglaAlertaPermanencium>(entity =>
        {
            entity.HasKey(e => e.IdRegla).HasName("PK__ReglaAle__E4F53D6178087C70");

            entity.ToTable(tb => tb.HasTrigger("trg_ReglaAlerta_Inmutable"));

            entity.HasIndex(e => e.DiasAnticipacion, "UQ_ReglaAlerta_Dias").IsUnique();

            entity.Property(e => e.FechaRegistro).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActivo).HasDefaultValue(true);
        });

        modelBuilder.Entity<ReporteProgramado>(entity =>
        {
            entity.HasKey(e => e.IdReporteProgramado).HasName("PK__ReporteP__AD9B0435A8839C6E");

            entity.ToTable("ReporteProgramado");

            entity.HasIndex(e => e.IdCliente, "IX_ReporteProgramado_Cli");

            entity.Property(e => e.CorreosDestinatarios)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.FechaRegistro).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Frecuencia)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.HoraEjecucion).HasPrecision(0);
            entity.Property(e => e.IsActivo).HasDefaultValue(true);
            entity.Property(e => e.TipoReporte)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.ToleranciaMinutos).HasDefaultValue(60);

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.ReporteProgramados)
                .HasForeignKey(d => d.IdCliente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ReporteProgramado_Clientes");
        });

        modelBuilder.Entity<SolicitudConsultaTradicional>(entity =>
        {
            entity.HasKey(e => e.IdSolicitudConsultaTradicional).HasName("PK__Solicitu__A407C024AC7B6735");

            entity.ToTable("SolicitudConsultaTradicional");

            entity.HasIndex(e => e.FechaSolicitud, "IX_SolicitudConsulta_Fecha");

            entity.Property(e => e.Canal)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.FechaRegistro).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.TipoConsulta)
                .HasMaxLength(30)
                .IsUnicode(false);

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.SolicitudConsultaTradicionals)
                .HasForeignKey(d => d.IdCliente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SolicitudConsulta_Clientes");

            entity.HasOne(d => d.IdUsuarioRegistroNavigation).WithMany(p => p.SolicitudConsultaTradicionals)
                .HasForeignKey(d => d.IdUsuarioRegistro)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_SolicitudConsulta_Usuario");
        });

        modelBuilder.Entity<UnidadBulto>(entity =>
        {
            entity.HasKey(e => e.IdUnidadBulto).HasName("PK_Bultos");

            entity.Property(e => e.NombreUnidadBulto)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.SiglaUnidadBulto)
                .HasMaxLength(50)
                .IsUnicode(false);
        });

        modelBuilder.Entity<UsuarioPortal>(entity =>
        {
            entity.HasKey(e => e.IdUsuarioPortal).HasName("PK__UsuarioP__37621167FD1979EA");

            entity.ToTable("UsuarioPortal");

            entity.HasIndex(e => e.IdCliente, "IX_UsuarioPortal_Cliente").HasFilter("([IdCliente] IS NOT NULL)");

            entity.HasIndex(e => e.Correo, "UQ__UsuarioP__60695A1903632E35").IsUnique();

            entity.HasIndex(e => e.TokenRecuperacionHash, "UX_UsuarioPortal_Token")
                .IsUnique()
                .HasFilter("([TokenRecuperacionHash] IS NOT NULL)");

            entity.Property(e => e.Apellidos)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.Correo)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.FechaRegistro).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActivo).HasDefaultValue(true);
            entity.Property(e => e.Nombres)
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .IsUnicode(false);
            entity.Property(e => e.Perfil)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.TokenRecuperacionHash)
                .HasMaxLength(32)
                .IsFixedLength();

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.UsuarioPortals)
                .HasForeignKey(d => d.IdCliente)
                .HasConstraintName("FK_UsuarioPortal_Clientes");
        });

        modelBuilder.Entity<vw_ExistenciasPorLote>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_ExistenciasPorLote");

            entity.Property(e => e.Entregado).HasColumnType("decimal(38, 3)");
            entity.Property(e => e.Ingresado).HasColumnType("decimal(12, 3)");
            entity.Property(e => e.Lote)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Saldo).HasColumnType("decimal(38, 3)");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
