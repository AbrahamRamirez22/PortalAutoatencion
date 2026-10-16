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

    public virtual DbSet<Cita> Cita { get; set; }

    public virtual DbSet<Cliente> Clientes { get; set; }

    public virtual DbSet<ConstanciaEntrega> ConstanciaEntregas { get; set; }

    public virtual DbSet<DetAutorizacionRetiro> DetAutorizacionRetiros { get; set; }

    public virtual DbSet<DetConstanciaEntrega> DetConstanciaEntregas { get; set; }

    public virtual DbSet<DetOrdenIngreso> DetOrdenIngresos { get; set; }

    public virtual DbSet<EjecucionReporte> EjecucionReportes { get; set; }

    public virtual DbSet<ExcepcionFranjaHoraria> ExcepcionFranjaHoraria { get; set; }

    public virtual DbSet<Facturado> Facturados { get; set; }

    public virtual DbSet<FranjaHoraria> FranjaHoraria { get; set; }

    public virtual DbSet<OrdenIngreso> OrdenIngresos { get; set; }

    public virtual DbSet<Producto> Productos { get; set; }

    public virtual DbSet<ReglaAlertaPermanencia> ReglaAlertaPermanencia { get; set; }

    public virtual DbSet<ReporteProgramado> ReporteProgramados { get; set; }

    public virtual DbSet<SolicitudConsultaTradicional> SolicitudConsultaTradicionals { get; set; }

    public virtual DbSet<UsuarioPortal> UsuarioPortals { get; set; }

    public virtual DbSet<VwExistenciasPorLote> VwExistenciasPorLotes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AlertaVencimientoAduanero>(entity =>
        {
            entity.HasKey(e => e.IdAlerta).HasName("PK__AlertaVe__D2CDBC4F249C0E39");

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
            entity.HasKey(e => e.IdAutorizacionRetiro).HasName("PK__Autoriza__970D639F30B93AB7");

            entity.HasIndex(e => new { e.IdCliente, e.FechaAutorizacion }, "IX_Autorizacion_Cliente").IsDescending(false, true);

            entity.Property(e => e.Correlativo)
                .HasMaxLength(20)
                .IsUnicode(false);

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.AutorizacionRetiros)
                .HasForeignKey(d => d.IdCliente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AutorizacionRetiros_Clientes");
        });

        modelBuilder.Entity<Bitacora>(entity =>
        {
            entity.HasKey(e => e.IdBitacora).HasName("PK__Bitacora__ED3A1B13B6021172");

            entity.ToTable("Bitacora");

            entity.HasIndex(e => new { e.Modulo, e.Accion, e.Resultado, e.FechaHora }, "IX_Bitacora_Conteo");

            entity.HasIndex(e => new { e.IdUsuarioPortal, e.FechaHora }, "IX_Bitacora_Usuario")
                .IsDescending(false, true)
                .HasFilter("([IdUsuarioPortal] IS NOT NULL)");

            entity.Property(e => e.Accion)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Detalle).HasMaxLength(1000);
            entity.Property(e => e.DireccionIp)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("DireccionIP");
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

        modelBuilder.Entity<Cita>(entity =>
        {
            entity.HasKey(e => e.IdCita).HasName("PK__Cita__394B0202FC48DFF7");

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
            entity.HasKey(e => e.IdCliente).HasName("PK__Clientes__D59466428D1496E6");

            entity.HasIndex(e => e.Ruc, "UQ__Clientes__CAF3326B6634B545").IsUnique();

            entity.Property(e => e.CorreosAlertaAduana)
                .HasMaxLength(500)
                .IsUnicode(false);
            entity.Property(e => e.IsPortalActivo).HasDefaultValue(true);
            entity.Property(e => e.NombreCliente)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.Ruc)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("RUC");
        });

        modelBuilder.Entity<ConstanciaEntrega>(entity =>
        {
            entity.HasKey(e => e.IdConstanciaEntrega).HasName("PK__Constanc__2248BCF7A92FF96A");

            entity.HasIndex(e => e.IdAutorizacionRetiro, "IX_Constancia_Autoriz");

            entity.Property(e => e.Correlativo)
                .HasMaxLength(20)
                .IsUnicode(false);

            entity.HasOne(d => d.IdAutorizacionRetiroNavigation).WithMany(p => p.ConstanciaEntregas)
                .HasForeignKey(d => d.IdAutorizacionRetiro)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ConstanciaEntregas_Autorizacion");
        });

        modelBuilder.Entity<DetAutorizacionRetiro>(entity =>
        {
            entity.HasKey(e => e.IdDetAutorizacionRetiro).HasName("PK__DetAutor__D5A55114E1F02E45");

            entity.HasIndex(e => e.IdAutorizacionRetiro, "IX_DetAutorizacion_Autoriz");

            entity.HasIndex(e => e.IdDetOrdenIngreso, "IX_DetAutorizacion_DetIng");

            entity.Property(e => e.NumeroGuia)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.SerieGuia)
                .HasMaxLength(10)
                .IsUnicode(false);

            entity.HasOne(d => d.IdAutorizacionRetiroNavigation).WithMany(p => p.DetAutorizacionRetiros)
                .HasForeignKey(d => d.IdAutorizacionRetiro)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetAutorizacion_Autorizacion");

            entity.HasOne(d => d.IdDetOrdenIngresoNavigation).WithMany(p => p.DetAutorizacionRetiros)
                .HasForeignKey(d => d.IdDetOrdenIngreso)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetAutorizacion_DetIngreso");
        });

        modelBuilder.Entity<DetConstanciaEntrega>(entity =>
        {
            entity.HasKey(e => e.IdDetConstanciaEntrega).HasName("PK__DetConst__E0D1E108B08DDE69");

            entity.HasIndex(e => e.IdConstanciaEntrega, "IX_DetConstancia_Constancia");

            entity.HasIndex(e => e.IdDetAutorizacionRetiro, "IX_DetConstancia_DetAut");

            entity.HasOne(d => d.IdConstanciaEntregaNavigation).WithMany(p => p.DetConstanciaEntregas)
                .HasForeignKey(d => d.IdConstanciaEntrega)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetConstancia_Constancia");

            entity.HasOne(d => d.IdDetAutorizacionRetiroNavigation).WithMany(p => p.DetConstanciaEntregas)
                .HasForeignKey(d => d.IdDetAutorizacionRetiro)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetConstancia_DetAutoriz");
        });

        modelBuilder.Entity<DetOrdenIngreso>(entity =>
        {
            entity.HasKey(e => e.IdDetOrdenIngreso).HasName("PK__DetOrden__0F3595FF0EC905C8");

            entity.HasIndex(e => e.IdOrdenIngreso, "IX_DetOrdenIngresos_Orden");

            entity.HasIndex(e => e.IdProducto, "IX_DetOrdenIngresos_Prod");

            entity.Property(e => e.Lote)
                .HasMaxLength(50)
                .IsUnicode(false);

            entity.HasOne(d => d.IdOrdenIngresoNavigation).WithMany(p => p.DetOrdenIngresos)
                .HasForeignKey(d => d.IdOrdenIngreso)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetOrdenIngresos_Orden");

            entity.HasOne(d => d.IdProductoNavigation).WithMany(p => p.DetOrdenIngresos)
                .HasForeignKey(d => d.IdProducto)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetOrdenIngresos_Producto");
        });

        modelBuilder.Entity<EjecucionReporte>(entity =>
        {
            entity.HasKey(e => e.IdEjecucionReporte).HasName("PK__Ejecucio__B77F0565EA7BFF7E");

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

        modelBuilder.Entity<ExcepcionFranjaHoraria>(entity =>
        {
            entity.HasKey(e => e.IdExcepcion).HasName("PK__Excepcio__6A7441158D5C4248");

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
            entity.HasKey(e => e.IdFacturado).HasName("PK__Facturad__B6462FB265DE99BF");

            entity.HasIndex(e => new { e.IdCliente, e.FechaEmision }, "IX_Facturados_Cliente").IsDescending(false, true);

            entity.HasIndex(e => new { e.SerieDoc, e.NumDoc }, "UQ_Facturados_Documento").IsUnique();

            entity.Property(e => e.Cobrado).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.Gravado).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.Moneda)
                .HasMaxLength(3)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.MontoIgv).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.NumDoc)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.Saldo).HasColumnType("decimal(12, 2)");
            entity.Property(e => e.SerieDoc)
                .HasMaxLength(10)
                .IsUnicode(false);
            entity.Property(e => e.Total).HasColumnType("decimal(12, 2)");

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.Facturados)
                .HasForeignKey(d => d.IdCliente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Facturados_Clientes");
        });

        modelBuilder.Entity<FranjaHoraria>(entity =>
        {
            entity.HasKey(e => e.IdFranjaHoraria).HasName("PK__FranjaHo__086EB4DCEECDD167");

            entity.HasIndex(e => new { e.DiaSemana, e.HoraInicio, e.HoraFin }, "UQ_FranjaHoraria_Horario").IsUnique();

            entity.Property(e => e.HoraFin).HasPrecision(0);
            entity.Property(e => e.HoraInicio).HasPrecision(0);
        });

        modelBuilder.Entity<OrdenIngreso>(entity =>
        {
            entity.HasKey(e => e.IdOrdenIngreso).HasName("PK__OrdenIng__ABED356F89DC5A51");

            entity.HasIndex(e => e.FechaVencimientoRegimen, "IX_OrdenIngresos_Aduanero").HasFilter("([IsAduanero]=(1) AND [FechaVencimientoRegimen] IS NOT NULL)");

            entity.HasIndex(e => new { e.IdCliente, e.FechaIngreso }, "IX_OrdenIngresos_Cliente").IsDescending(false, true);

            entity.Property(e => e.Correlativo)
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.DescripcionMercaderia)
                .HasMaxLength(255)
                .IsUnicode(false);

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.OrdenIngresos)
                .HasForeignKey(d => d.IdCliente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OrdenIngresos_Clientes");
        });

        modelBuilder.Entity<Producto>(entity =>
        {
            entity.HasKey(e => e.IdProducto).HasName("PK__Producto__09889210AFA654F8");

            entity.HasIndex(e => new { e.IdCliente, e.Codigo }, "IX_Productos_Cliente");

            entity.Property(e => e.Codigo)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.Descripcion)
                .HasMaxLength(300)
                .IsUnicode(false);
            entity.Property(e => e.UnidadBulto)
                .HasMaxLength(10)
                .IsUnicode(false);

            entity.HasOne(d => d.IdClienteNavigation).WithMany(p => p.Productos)
                .HasForeignKey(d => d.IdCliente)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Productos_Clientes");
        });

        modelBuilder.Entity<ReglaAlertaPermanencia>(entity =>
        {
            entity.HasKey(e => e.IdRegla).HasName("PK__ReglaAle__E4F53D616B9B6DC3");

            entity.ToTable(tb => tb.HasTrigger("trg_ReglaAlerta_Inmutable"));

            entity.HasIndex(e => e.DiasAnticipacion, "UQ_ReglaAlerta_Dias").IsUnique();

            entity.Property(e => e.FechaRegistro).HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.IsActivo).HasDefaultValue(true);
        });

        modelBuilder.Entity<ReporteProgramado>(entity =>
        {
            entity.HasKey(e => e.IdReporteProgramado).HasName("PK__ReporteP__AD9B04359672B0DD");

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
            entity.HasKey(e => e.IdSolicitudConsultaTradicional).HasName("PK__Solicitu__A407C0248A228746");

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

        modelBuilder.Entity<UsuarioPortal>(entity =>
        {
            entity.HasKey(e => e.IdUsuarioPortal).HasName("PK__UsuarioP__376211670E3BAB5D");

            entity.ToTable("UsuarioPortal");

            entity.HasIndex(e => e.IdCliente, "IX_UsuarioPortal_Cliente").HasFilter("([IdCliente] IS NOT NULL)");

            entity.HasIndex(e => e.Correo, "UQ__UsuarioP__60695A199D431DED").IsUnique();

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

        modelBuilder.Entity<VwExistenciasPorLote>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_ExistenciasPorLote");

            entity.Property(e => e.Lote)
                .HasMaxLength(50)
                .IsUnicode(false);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
