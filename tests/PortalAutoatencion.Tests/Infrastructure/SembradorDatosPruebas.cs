// ============================================================
// SembradorDatosPruebas
// Crea entidades ficticias válidas en SQLite en memoria para
// probar servicios reales sin tocar la base de datos productiva.
// ============================================================

using PortalAutoatencion.Web.Models.Citas;
using Microsoft.AspNetCore.Identity;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models;

namespace PortalAutoatencion.Tests.Infraestructura;

public static class SembradorDatosPruebas
{
    public const string ClavePorDefecto = "Portal2026";

    private static readonly PasswordHasher<UsuarioPortal> Cifrador = new();

    public static Cliente CrearCliente(
        PortalDbContext contexto,
        string nombre = "Cliente Demo A S.A.C.",
        string ruc = "20100000001",
        bool portalActivo = true,
        string? correosAlerta = "alertas.a@demo.test")
    {
        var cliente = new Cliente
        {
            NombreCliente = nombre,
            IdTipoCliente = 1,
            IdTipoDocIdentidad = 1,
            NumeroDocIdentidad = ruc,
            PartidaElectrónica = "11000001",
            RepresentanteLegal = "Representante Demo",
            DniRepresentanteLegal = "12345678",
            IdPais = 1,
            Telefono = "999000111",
            Email1 = "contacto@demo.test",
            Email2 = "",
            Email3 = "",
            DiasPago = 30,
            CuentaDetraccion = "",
            Web = "",
            Observacion = "",
            FechaReg = DateTime.UtcNow.AddHours(-5),
            IdUsuario = 1,
            RubroEmpresarial = "Logística",
            PorcAreaManiobra = 0m,
            DiaCorteFacturacion = 1,
            EmailSolicitarOrdenServicio = "",
            CorreosAlertaAduana = correosAlerta,
            IsPortalActivo = portalActivo
        };

        contexto.Clientes.Add(cliente);
        contexto.SaveChanges();
        return cliente;
    }

    public static UsuarioPortal CrearUsuario(
        PortalDbContext contexto,
        string correo,
        string perfil = Perfiles.Cliente,
        int? idCliente = null,
        string clavePlana = ClavePorDefecto,
        bool activo = true,
        bool requiereCambioPassword = false,
        string? hashManual = null)
    {
        var usuario = new UsuarioPortal
        {
            IdCliente = idCliente,
            Perfil = perfil,
            Nombres = "Usuario",
            Apellidos = "Pruebas",
            Correo = correo,
            PasswordHash = "",
            IntentosFallidos = 0,
            BloqueadoHasta = null,
            RequiereCambioPassword = requiereCambioPassword,
            IsActivo = activo,
            FechaRegistro = DateTime.UtcNow.AddHours(-5)
        };

        usuario.PasswordHash = hashManual ?? Cifrador.HashPassword(usuario, clavePlana);

        contexto.UsuarioPortals.Add(usuario);
        contexto.SaveChanges();
        return usuario;
    }

    public static UnidadBulto CrearUnidadBulto(
        PortalDbContext contexto,
        string sigla = "CJ",
        string nombre = "Caja")
    {
        var unidad = new UnidadBulto
        {
            SiglaUnidadBulto = sigla,
            NombreUnidadBulto = nombre,
            IdUnidadSunat = 1
        };

        contexto.UnidadBultos.Add(unidad);
        contexto.SaveChanges();
        return unidad;
    }

    public static Producto CrearProducto(
        PortalDbContext contexto,
        int idCliente,
        short idUnidadBulto,
        string codigo = "PROD-001",
        string descripcion = "Mercadería Demo")
    {
        var producto = new Producto
        {
            IdFamiliaProducto = 1,
            IdCliente = idCliente,
            CodigoProducto = codigo,
            Descripcion1 = descripcion,
            Descripcion2 = "",
            Descripcion3 = "",
            Descripcion4 = "",
            Descripcion5 = "",
            IdUnidad = idUnidadBulto,
            IdTipoMercaderia = 1
        };

        contexto.Productos.Add(producto);
        contexto.SaveChanges();
        return producto;
    }

    public static OrdenIngreso CrearOrdenIngreso(
        PortalDbContext contexto,
        int idCliente,
        short idUnidadBulto,
        string correlativo = "OI-0001",
        bool esAduanero = true,
        DateOnly? fechaVencimientoRegimen = null,
        DateTime? fechaIngreso = null,
        decimal cantidadBultos = 100m,
        string descripcionMercaderia = "Carga logística de prueba")
    {
        var ingreso = fechaIngreso ?? DateTime.Today.AddDays(-30);
        var orden = new OrdenIngreso
        {
            IsCerrada = false,
            Correlativo = correlativo,
            Ano = ingreso.Year.ToString(),
            FechaIngreso = ingreso,
            IsAduanero = esAduanero,
            IdNave = 1,
            IdCliente = idCliente,
            DescripcionMercaderia = descripcionMercaderia,
            CantidadBultos = cantidadBultos,
            IdUnidadBulto = idUnidadBulto,
            NumeroDocumentoRef = "DOC-REF-001",
            IdAgenciaAduanera = 1,
            NumeroOrdenAgenciaAduanera = "OA-0001",
            IdTipoIngreso = 1,
            Observacion = "",
            IdPais = 1,
            Dua = esAduanero ? "118-2026-70-000001" : "",
            DuaNacionalizacionResu = "",
            FechaNumeracionDua = DateOnly.FromDateTime(ingreso),
            PlazoRegimen = 180,
            FechaVencimientoRegimen = fechaVencimientoRegimen,
            IdTipoTransporte = 1,
            IdEmpresaTransporte = 1,
            Manifiesto = "MAN-0001",
            NumDocTransporte = "BL-0001",
            IdTerminalAlmacenamiento = 1,
            FecReg = DateTime.UtcNow.AddHours(-5),
            IdUsuario = 1,
            IsOrdenParaFacturar = false,
            IdAtendidoPor = 1
        };

        contexto.OrdenIngresos.Add(orden);
        contexto.SaveChanges();
        return orden;
    }

    public static DetOrdenIngreso CrearDetalleOrdenIngreso(
        PortalDbContext contexto,
        int idOrdenIngreso,
        int idProducto,
        short idUnidadBulto,
        decimal cantidadBulto,
        string lote = "LOTE-01",
        DateOnly? fechaVencimientoProducto = null)
    {
        var detalle = new DetOrdenIngreso
        {
            IdOrdenIngreso = idOrdenIngreso,
            IdNave = 1,
            IdZona = 1,
            IdProducto = idProducto,
            DescripcionProducto1 = "Detalle mercadería demo",
            DescripcionProducto2 = "",
            DescripcionProducto3 = "",
            DescripcionProducto4 = "",
            DescripcionProducto5 = "",
            FechaVencimiento = fechaVencimientoProducto,
            IdUnidadBulto = idUnidadBulto,
            CantidadBulto = cantidadBulto,
            CantidadDispBultoGuia = cantidadBulto,
            CantidadDispBultoAutRet = cantidadBulto,
            IdUnidadComercial = 1,
            IdUnidadFisica = 1,
            IdTipoMercaderia = 1,
            SeriePoliza = "0001",
            FacturaComercial = "FC-0001",
            NumDocTransporte = "BL-0001",
            PartidaArancelaria = "0000.00.00.00",
            Lote = lote
        };

        contexto.DetOrdenIngresos.Add(detalle);
        contexto.SaveChanges();
        return detalle;
    }

    public static DetAutorizacionRetiro CrearRetiroAutorizado(
        PortalDbContext contexto,
        int idCliente,
        int idOrdenIngreso,
        int idDetOrdenIngreso,
        decimal cantidadBulto,
        string correlativo = "AR-0001",
        bool esAduanero = true,
        bool anulada = false)
    {
        var hoy = DateTime.Today;
        var autorizacion = new AutorizacionRetiro
        {
            Correlativo = correlativo,
            IsAduanero = esAduanero,
            IdCliente = idCliente,
            FechaAutorizacion = hoy,
            NumDocumentoRef = "REF-RET-001",
            IdOrdenIngreso = idOrdenIngreso,
            DuaNacionalizacion = "",
            DuaNacionalizacionResu = "",
            FechaNumeracion = DateOnly.FromDateTime(hoy),
            CantidadTotal = cantidadBulto,
            FechaCancelacion = DateOnly.FromDateTime(hoy),
            IdBanco = 1,
            Canal = 1,
            FecReg = DateTime.UtcNow.AddHours(-5),
            IdUsuario = 1,
            IsAnulada = anulada,
            Observacion = "",
            IsDesglose = false
        };

        contexto.AutorizacionRetiros.Add(autorizacion);
        contexto.SaveChanges();

        var detalle = new DetAutorizacionRetiro
        {
            IdAutorizacionRetiro = autorizacion.IdAutorizacionRetiro,
            IdDetOrdenIngreso = idDetOrdenIngreso,
            SerieGuia = "0001",
            NumeroGuia = "0000001",
            CantidadBulto = cantidadBulto
        };

        contexto.DetAutorizacionRetiros.Add(detalle);
        contexto.SaveChanges();
        return detalle;
    }

    public static byte ObtenerDiaSemanaIso(DateTime fecha) =>
        (byte)(fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek);

    public static FranjaHorarium CrearFranjaHoraria(
        PortalDbContext contexto,
        byte diaSemanaIso,
        TimeOnly? horaInicio = null,
        TimeOnly? horaFin = null,
        int capacidad = 3)
    {
        var franja = new FranjaHorarium
        {
            DiaSemana = diaSemanaIso,
            HoraInicio = horaInicio ?? new TimeOnly(9, 0),
            HoraFin = horaFin ?? new TimeOnly(10, 0),
            Capacidad = capacidad
        };

        contexto.FranjaHoraria.Add(franja);
        contexto.SaveChanges();
        return franja;
    }

    public static ExcepcionFranjaHorarium CrearExcepcionFranja(
        PortalDbContext contexto,
        int idFranjaHoraria,
        DateOnly fecha,
        int capacidad,
        int idUsuarioRegistro,
        string motivo = "Mantenimiento programado")
    {
        var excepcion = new ExcepcionFranjaHorarium
        {
            IdFranjaHoraria = idFranjaHoraria,
            Fecha = fecha,
            Capacidad = capacidad,
            Motivo = motivo,
            IdUsuarioRegistro = idUsuarioRegistro,
            FechaRegistro = DateTime.UtcNow.AddHours(-5)
        };

        contexto.ExcepcionFranjaHoraria.Add(excepcion);
        contexto.SaveChanges();
        return excepcion;
    }

    public static Citum CrearCita(
        PortalDbContext contexto,
        int idCliente,
        int idUsuarioRegistro,
        int idFranjaHoraria,
        DateOnly fecha,
        string estado = EstadoCita.Pendiente,
        string placa = "ABC-123",
        string tipoOperacion = "Ingreso",
        string canal = "Portal",
        string? codigo = null)
    {
        var cita = new Citum
        {
            Codigo = codigo ?? $"CIT-{contexto.Cita.Count() + 1:D8}",
            IdCliente = idCliente,
            IdUsuarioRegistro = idUsuarioRegistro,
            IdFranjaHoraria = idFranjaHoraria,
            Fecha = fecha,
            TipoOperacion = tipoOperacion,
            Canal = canal,
            PlacaVehiculo = placa,
            NombreConductor = "Conductor Pruebas",
            LicenciaConductor = "Q12345678",
            NombreEmpresaTransporte = "Transportes Demo S.A.C.",
            Estado = estado,
            FechaRegistro = DateTime.UtcNow.AddHours(-5),
            RowVer = new byte[] { 1 }
        };

        contexto.Cita.Add(cita);
        contexto.SaveChanges();
        return cita;
    }

    public static ReporteProgramado CrearReporteProgramado(
        PortalDbContext contexto,
        int idCliente,
        string tipoReporte = "Existencias",
        string frecuencia = "Semanal",
        bool activo = true)
    {
        var reporte = new ReporteProgramado
        {
            IdCliente = idCliente,
            TipoReporte = tipoReporte,
            Frecuencia = frecuencia,
            DiaEjecucion = 1,
            HoraEjecucion = new TimeOnly(8, 0),
            ToleranciaMinutos = 30,
            CorreosDestinatarios = "reportes@demo.test",
            IsActivo = activo,
            FechaRegistro = new DateTime(2026, 1, 1, 8, 0, 0)
        };

        contexto.Set<ReporteProgramado>().Add(reporte);
        contexto.SaveChanges();
        return reporte;
    }

    public static EjecucionReporte CrearEjecucionReporte(
        PortalDbContext contexto,
        int idReporteProgramado,
        DateTime fechaLimite,
        string estado = "Enviado",
        DateTime? fechaEnvio = null)
    {
        var ejecucion = new EjecucionReporte
        {
            IdReporteProgramado = idReporteProgramado,
            FechaLimite = fechaLimite,
            FechaEnvio = fechaEnvio,
            Estado = estado,
            IsPlazoCumplido = estado == "Enviado" && fechaEnvio.HasValue
                ? fechaEnvio.Value <= fechaLimite
                : null
        };

        contexto.Set<EjecucionReporte>().Add(ejecucion);
        contexto.SaveChanges();
        return ejecucion;
    }

    public static Bitacora CrearRegistroBitacora(
        PortalDbContext contexto,
        int? idUsuarioPortal,
        string usuarioIntentado,
        string modulo,
        string accion,
        string resultado,
        DateTime fechaHora,
        string detalle = "Consulta registrada")
    {
        var registro = new Bitacora
        {
            IdUsuarioPortal = idUsuarioPortal,
            UsuarioIntentado = usuarioIntentado,
            Modulo = modulo,
            Accion = accion,
            EntidadAfectada = modulo,
            RegistroAfectadoId = "1",
            Resultado = resultado,
            DireccionIP = "127.0.0.1",
            UserAgent = "TestAgent",
            Detalle = detalle,
            FechaHora = fechaHora
        };

        contexto.Bitacoras.Add(registro);
        contexto.SaveChanges();
        return registro;
    }

    public static SolicitudConsultaTradicional CrearConsultaTradicional(
        PortalDbContext contexto,
        int idCliente,
        int idUsuarioRegistro,
        DateTime fechaSolicitud,
        string canal = "WhatsApp",
        string tipoConsulta = "Existencias")
    {
        var solicitud = new SolicitudConsultaTradicional
        {
            IdCliente = idCliente,
            IdUsuarioRegistro = idUsuarioRegistro,
            FechaSolicitud = fechaSolicitud,
            Canal = canal,
            TipoConsulta = tipoConsulta,
            FechaRegistro = fechaSolicitud
        };

        contexto.Set<SolicitudConsultaTradicional>().Add(solicitud);
        contexto.SaveChanges();
        return solicitud;
    }

    public static ReglaAlertaPermanencium CrearReglaAlerta(
        PortalDbContext contexto,
        int diasAnticipacion,
        bool activo = true)
    {
        var regla = new ReglaAlertaPermanencium
        {
            DiasAnticipacion = diasAnticipacion,
            IsActivo = activo,
            FechaRegistro = new DateTime(2026, 1, 1, 8, 0, 0)
        };

        contexto.Set<ReglaAlertaPermanencium>().Add(regla);
        contexto.SaveChanges();
        return regla;
    }

    public static AlertaVencimientoAduanero CrearAlertaAduanera(
        PortalDbContext contexto,
        int idOrdenIngreso,
        int idRegla,
        DateOnly fechaVencimiento,
        string estado = "Enviada",
        DateTime? fechaAlerta = null)
    {
        var alerta = new AlertaVencimientoAduanero
        {
            IdOrdenIngreso = idOrdenIngreso,
            IdRegla = idRegla,
            FechaVencimiento = fechaVencimiento,
            FechaAlerta = fechaAlerta ?? new DateTime(2026, 11, 15, 9, 0, 0),
            Estado = estado,
            CorreosNotificados = "alertas@demo.test"
        };

        contexto.Set<AlertaVencimientoAduanero>().Add(alerta);
        contexto.SaveChanges();
        return alerta;
    }

    public static DetConstanciaEntrega CrearEntregaConstancia(
        PortalDbContext contexto,
        int idCliente,
        DetAutorizacionRetiro detalleRetiro,
        decimal cantidadBulto,
        string correlativo = "CE-0001",
        DateTime? fechaConstancia = null,
        bool anulada = false)
    {
        var fecha = fechaConstancia ?? new DateTime(2026, 11, 10, 10, 0, 0);

        var constancia = new ConstanciaEntrega
        {
            Correlativo = correlativo,
            FechaConstancia = fecha,
            IdAutorizacionRetiro = detalleRetiro.IdAutorizacionRetiro,
            IdVigilancia = 1,
            IdEntregadoA = idCliente,
            IdResponsableDespacho = 1,
            IdTransportista = 1,
            AreaLiberada = 0m,
            DniResponsableCliente = "12345678",
            ResponsableCliente = "Responsable Demo",
            IdTipoRetiro = 1,
            CantidadPaletas = 1,
            Observacion = "",
            FecReg = fecha,
            IdUsuario = 1,
            IsAnulada = anulada,
            IdPesado = 1
        };

        contexto.Set<ConstanciaEntrega>().Add(constancia);
        contexto.SaveChanges();

        var detalle = new DetConstanciaEntrega
        {
            IdConstanciaEntrega = constancia.IdConstanciaEntrega,
            IdDetAutorizacionRetiro = detalleRetiro.IdDetAutorizacionRetiro,
            CantidadBulto = cantidadBulto,
            CantidadComercial = cantidadBulto,
            CantidadFisica = cantidadBulto,
            CantidadPaletas = 1,
            Observacion = "",
            PesoNeto = cantidadBulto * 10m
        };

        contexto.Set<DetConstanciaEntrega>().Add(detalle);
        contexto.SaveChanges();
        return detalle;
    }

    public static Moneda CrearMoneda(
        PortalDbContext contexto,
        string codigo = "PEN",
        string nombre = "Soles",
        string simbolo = "S/")
    {
        var moneda = new Moneda
        {
            CodigoMoneda = codigo,
            NombreMoneda = nombre,
            SimboloMoneda = simbolo
        };

        contexto.Set<Moneda>().Add(moneda);
        contexto.SaveChanges();
        return moneda;
    }

    public static Facturado CrearFactura(
        PortalDbContext contexto,
        int idCliente,
        short idMoneda,
        string serie = "F001",
        string numdoc = "00010001",
        DateOnly? fechaEmision = null,
        DateOnly? fechaVencimiento = null,
        decimal total = 1180m,
        decimal cobrado = 0m,
        bool anulado = false)
    {
        var emision = fechaEmision ?? DateOnly.FromDateTime(DateTime.Today.AddDays(-10));
        var vencimiento = fechaVencimiento ?? DateOnly.FromDateTime(DateTime.Today.AddDays(20));
        var gravado = Math.Round(total / 1.18m, 2);
        var igv = total - gravado;

        var factura = new Facturado
        {
            IdTipoFacturacion = 1,
            IdTipoComprobantePago = 1,
            Serie = serie,
            Numdoc = numdoc,
            FechaEmision = emision,
            IdCliente = idCliente,
            Direccion = "Av. Demo 123, Lima",
            IdMoneda = idMoneda,
            TipoCambio = 3.75m,
            FechaVencimiento = vencimiento,
            IdCondicionPago = 1,
            DctoItems = 0m,
            DctoPorc = 0m,
            DctoTotal = 0m,
            Exonerado = 0m,
            Inafecto = 0m,
            Gravado = gravado,
            PorcIgv = 18m,
            MontoIgv = igv,
            Anticipo = 0m,
            IsAnticipo = false,
            IsAnticipoAplicado = false,
            OtrosCargos = 0m,
            Gratuito = 0m,
            Total = total,
            Cobrado = cobrado,
            Saldo = total - cobrado,
            Observacion = "",
            IsAnulado = anulado,
            IdMotivoAnulComprobante = 0,
            ImporteDetraccion = 0m,
            IdContrato = 1,
            Mes = emision.ToString("yyyyMM"),
            FechaReg = new DateTime(2026, 11, 1, 9, 0, 0),
            IdUsuario = 1
        };

        contexto.Facturados.Add(factura);
        contexto.SaveChanges();
        return factura;
    }
}