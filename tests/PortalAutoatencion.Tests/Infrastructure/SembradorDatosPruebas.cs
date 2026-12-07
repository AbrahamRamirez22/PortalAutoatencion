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
}