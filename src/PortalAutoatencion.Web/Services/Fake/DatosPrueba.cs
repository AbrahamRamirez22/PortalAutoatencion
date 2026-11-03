// ============================================================
// DatosPrueba
// Copia en memoria de las tablas de la BD PortalLogistico
// (DDL_Portal_MVP_v2 de Carlos) con los datos de Script_TestBD,
// más algunas filas extra para que se vean todos los casos
// (plazo vencido, en plazo, despacho pendiente, entrega parcial).
//
// Los servicios Fake consultan estas listas con LINQ, igual que
// el backend real consultará SQL Server con Entity Framework.
// Las fechas se calculan desde hoy para que siempre estén vigentes.
// ============================================================

namespace PortalAutoatencion.Web.Services.Fake;

public static class DatosPrueba
{
    private static DateTime Hoy => DateTime.Today;

    // Correlativo con el año de la fecha. Ej.: OI-2025-00101
    private static string Num(string prefijo, DateTime fecha, int n) => $"{prefijo}-{fecha.Year}-{n:00000}";

    // ============================================================
    // Filas de cada tabla (mismos nombres de columnas que la BD)
    // ============================================================
    public record Cliente(int IdCliente, string NombreCliente, string RUC, bool IsPortalActivo, string? CorreosAlertaAduana);

    public class UsuarioPortal
    {
        public int IdUsuarioPortal { get; init; }
        public int? IdCliente { get; init; }
        public string Perfil { get; init; } = "";
        public string Nombres { get; init; } = "";
        public string Apellidos { get; init; } = "";
        public string Correo { get; init; } = "";
        public string Password { get; set; } = "";          // en la BD real: PasswordHash
        public int IntentosFallidos { get; set; }
        public DateTime? BloqueadoHasta { get; set; }
        public bool IsActivo { get; set; } = true;          // set: el administrador puede desactivarlo
        public bool RequiereCambioPassword { get; set; }    // true = entró con contraseña temporal
    }

    public record Producto(int IdProducto, int IdCliente, string Codigo, string Descripcion, string UnidadBulto);

    public record OrdenIngreso(int IdOrdenIngreso, int IdCliente, DateTime FechaIngreso, string Correlativo, int Ano,
                               bool IsAduanero, string? DescripcionMercaderia, DateTime? FechaVencimientoRegimen);

    public record DetOrdenIngreso(int IdDetOrdenIngreso, int IdOrdenIngreso, int IdProducto, string? Lote,
                                  DateTime? FechaVencimiento, int CantidadBulto);

    public record AutorizacionRetiro(int IdAutorizacionRetiro, int IdCliente, string Correlativo, DateTime FechaAutorizacion);

    public record DetAutorizacionRetiro(int IdDetAutorizacionRetiro, int IdAutorizacionRetiro, int IdDetOrdenIngreso,
                                        int CantidadBultos, string? SerieGuia, string? NumeroGuia);

    public record ConstanciaEntrega(int IdConstanciaEntrega, int IdAutorizacionRetiro, string Correlativo, DateTime FechaConstancia);

    public record DetConstanciaEntrega(int IdDetConstanciaEntrega, int IdConstanciaEntrega, int IdDetAutorizacionRetiro, int CantidadBultos);

    public record ReglaAlerta(int IdRegla, int DiasAnticipacion, bool IsActivo);

    public record AlertaVencimiento(int IdAlerta, int IdOrdenIngreso, int IdRegla, DateTime FechaVencimiento,
                                    DateTime FechaAlerta, string Estado, string? CorreosNotificados);

    // ============================================================
    // 1. Clientes
    // ============================================================
    public static readonly List<Cliente> Clientes =
    [
        new(1, "Alicorp S.A.A.",              "20100055237", true,  "aduanas@alicorp.com.pe;comex@alicorp.com.pe"),
        new(2, "Gloria S.A.",                 "20100190797", true,  "importaciones@gloria.com.pe"),
        new(3, "Importaciones Callao S.A.C.", "20512345678", false, null),
    ];

    // ============================================================
    // 2. Usuarios del portal (contraseña de prueba de todos: 123456)
    // ============================================================
    public static readonly List<UsuarioPortal> Usuarios =
    [
        new() { IdUsuarioPortal = 1, Perfil = "Administrador", Nombres = "Carlos", Apellidos = "Perez",   Correo = "admin@portal.pe",    Password = "123456" },
        new() { IdUsuarioPortal = 2, Perfil = "Operador",      Nombres = "Jorge",  Apellidos = "Ramirez", Correo = "almacen@portal.pe",  Password = "123456" },
        new() { IdUsuarioPortal = 3, Perfil = "Cliente", IdCliente = 1, Nombres = "Ana",  Apellidos = "Torres",  Correo = "cliente@alicorp.pe", Password = "123456" },
        new() { IdUsuarioPortal = 4, Perfil = "Cliente", IdCliente = 2, Nombres = "Luis", Apellidos = "Mendoza", Correo = "cliente@gloria.pe",  Password = "123456" },
    ];

    // ============================================================
    // 3. Productos (1–5 del script; 6–9 extra)
    // ============================================================
    public static readonly List<Producto> Productos =
    [
        new(1, 1, "SKU-ALI-001", "Aceite Vegetal Primor Premium Caja x 12 Botellas 1L",       "CAJ"),
        new(2, 1, "SKU-ALI-002", "Harina Industrial Blanca Flor Saco Polipropileno x 50Kg",   "SAC"),
        new(3, 1, "SKU-ALI-003", "Manteca Industrial Nieve Pallet Exportacion x 40 Cajas",     "PAL"),
        new(4, 2, "SKU-GLO-001", "Leche Evaporada Etiqueta Azul Bandeja x 24 Latas",           "BAN"),
        new(5, 2, "SKU-GLO-002", "Suero de Leche Desmineralizado Importado BigBag x 1000Kg",   "BIG"),
        new(6, 1, "SKU-ALI-004", "Fideos Don Vittorio Spaghetti Caja x 20 Bolsas 500g",        "CAJ"),
        new(7, 1, "SKU-ALI-005", "Detergente Opal Ultra Saco x 15Kg",                          "SAC"),
        new(8, 1, "SKU-ALI-006", "Aceite de Palma Crudo Cilindro x 190Kg",                     "CIL"),
        new(9, 1, "SKU-ALI-007", "Cacao en Grano Importado Saco x 60Kg",                       "SAC"),
    ];

    // ============================================================
    // 4. Órdenes de ingreso (1–4 del script; 5–8 extra)
    // ============================================================
    public static List<OrdenIngreso> OrdenesIngreso =>
    [
        Orden(1, 1, Hoy.AddMonths(-11),            101, true,  "Insumos oleaginosos DAM 118-2025-70-00124", 25),
        Orden(2, 1, Hoy.AddMonths(-11),            145, true,  "Trigo duro importado DAM 118-2025-70-00199", 12),
        Orden(3, 1, Hoy.AddMonths(-2),              12, false, "Producto terminado nacional lote planta Callao", null),
        Orden(4, 2, Hoy.AddMonths(-11),            210, true,  "Suero lacteo importado DAM 118-2025-70-00310", 5),
        Orden(5, 1, Hoy.AddMonths(-12).AddDays(-8), 88, true,  "Aceite de palma crudo DAM 118-2025-70-00071", -8),
        Orden(6, 1, Hoy.AddMonths(-5),              31, true,  "Insumos de panificacion DAM 118-2026-70-00052", 190),
        Orden(7, 1, Hoy.AddDays(-20),               58, true,  "Cacao en grano importado DAM 118-2026-70-00140", 345),
        Orden(8, 1, Hoy.AddDays(-40),               49, false, "Fideos y detergentes produccion local", null),
    ];

    private static OrdenIngreso Orden(int id, int idCliente, DateTime fecha, int n, bool aduanero, string descripcion, int? diasParaVencer) =>
        new(id, idCliente, fecha, Num("OI", fecha, n), fecha.Year, aduanero, descripcion,
            diasParaVencer is null ? null : Hoy.AddDays(diasParaVencer.Value));

    public static List<DetOrdenIngreso> DetOrdenesIngreso =>
    [
        new(1,  1, 1, "LT-2025-A1", Hoy.AddMonths(6),  500),
        new(2,  1, 2, "LT-2025-A2", Hoy.AddMonths(8),  300),
        new(3,  2, 3, "LT-2025-B1", Hoy.AddMonths(4),  120),
        new(4,  3, 1, "LT-2026-N1", Hoy.AddMonths(12), 1000),
        new(5,  4, 5, "LT-2025-G1", Hoy.AddMonths(3),  80),
        new(6,  5, 8, "LT-2025-P1", Hoy.AddMonths(10), 60),
        new(7,  6, 2, "LT-2026-A3", Hoy.AddMonths(9),  450),
        new(8,  6, 1, "LT-2026-A4", Hoy.AddMonths(7),  200),
        new(9,  7, 9, "LT-2026-C1", Hoy.AddMonths(14), 220),
        new(10, 8, 6, "LT-2026-N2", Hoy.AddMonths(11), 600),
        new(11, 8, 7, "LT-2026-N3", null,              350),
    ];

    // ============================================================
    // 5. Autorizaciones de retiro y su detalle (1–3 del script; 4–5 extra)
    // ============================================================
    public static List<AutorizacionRetiro> Autorizaciones =>
    [
        new(1, 1, Num("AR", Hoy, 51), Hoy.AddDays(-10).AddHours(9)),
        new(2, 1, Num("AR", Hoy, 88), Hoy.AddDays(-2).AddHours(10)),
        new(3, 2, Num("AR", Hoy, 95), Hoy.AddDays(-1).AddHours(8)),
        new(4, 1, Num("AR", Hoy, 97), Hoy.AddHours(8)),             // aún sin constancia → pendiente
        new(5, 1, Num("AR", Hoy, 72), Hoy.AddDays(-6).AddHours(11)),
    ];

    public static readonly List<DetAutorizacionRetiro> DetAutorizaciones =
    [
        new(1, 1, 1,  200, "T001", "00045120"),
        new(2, 2, 1,  150, "T001", "00045890"),
        new(3, 2, 4,  400, "T001", "00045891"),
        new(4, 3, 5,  30,  "T002", "00012004"),
        new(5, 4, 7,  100, "T001", "00046010"),
        new(6, 4, 10, 120, "T001", "00046011"),
        new(7, 5, 9,  40,  "T001", "00045600"),
        new(8, 5, 11, 50,  "T001", "00045601"),
    ];

    // ============================================================
    // 6. Constancias de entrega y su detalle (lo que salió de verdad)
    // ============================================================
    public static List<ConstanciaEntrega> Constancias =>
    [
        new(1, 1, Num("CE", Hoy, 51), Hoy.AddDays(-9).AddHours(15)),
        new(2, 2, Num("CE", Hoy, 88), Hoy.AddDays(-1).AddHours(16)),
        new(3, 3, Num("CE", Hoy, 95), Hoy.AddHours(10)),
        new(4, 5, Num("CE", Hoy, 72), Hoy.AddDays(-5).AddHours(14)),
    ];

    public static readonly List<DetConstanciaEntrega> DetConstancias =
    [
        new(1, 1, 1, 200),
        new(2, 2, 2, 120),   // entrega parcial: se autorizaron 150
        new(3, 2, 3, 400),
        new(4, 3, 4, 30),
        new(5, 4, 7, 40),
        new(6, 4, 8, 50),
    ];

    // ============================================================
    // 7. Reglas y alertas de vencimiento aduanero
    // ============================================================
    public static readonly List<ReglaAlerta> Reglas =
    [
        new(1, 30, true),
        new(2, 15, true),
        new(3, 7,  true),
    ];

    public static List<AlertaVencimiento> Alertas =>
    [
        Alerta(1, 1, 1, 25, -5,  "cliente@alicorp.pe;aduanas@alicorp.com.pe"),
        Alerta(2, 2, 1, 12, -18, "cliente@alicorp.pe;aduanas@alicorp.com.pe"),
        Alerta(3, 2, 2, 12, -3,  "cliente@alicorp.pe;aduanas@alicorp.com.pe"),
        Alerta(4, 4, 3, 5,  -2,  "cliente@gloria.pe;importaciones@gloria.com.pe"),
        Alerta(5, 5, 3, -8, -15, "cliente@alicorp.pe;aduanas@alicorp.com.pe"),
    ];

    // diasParaVencer: vencimiento del régimen; diasAtras: cuándo se envió la alerta
    private static AlertaVencimiento Alerta(int id, int idOrden, int idRegla, int diasParaVencer, int diasAtras, string correos) =>
        new(id, idOrden, idRegla, Hoy.AddDays(diasParaVencer), Hoy.AddDays(diasAtras).AddHours(7), "Enviada", correos);

    // ============================================================
    // 8. Facturados (los 4 del script)
    // ============================================================
    public record Facturado(int IdFacturado, int IdCliente, string SerieDoc, string NumDoc, DateTime FechaEmision,
                            DateTime FechaVencimiento, string Moneda, decimal Gravado, decimal MontoIgv,
                            decimal Total, decimal Cobrado, decimal Saldo);

    public static List<Facturado> Facturados =>
    [
        new(1, 1, "F001", "00015420", Hoy.AddDays(-30), Hoy.AddDays(-15), "USD", 2500.00m, 450.00m, 2950.00m, 2950.00m, 0.00m),
        new(2, 1, "F001", "00015890", Hoy.AddDays(-10), Hoy.AddDays(5),   "USD", 1800.00m, 324.00m, 2124.00m, 500.00m,  1624.00m),
        new(3, 1, "F001", "00016002", Hoy.AddDays(-5),  Hoy.AddDays(25),  "PEN", 4200.00m, 756.00m, 4956.00m, 0.00m,    4956.00m),
        new(4, 2, "F001", "00016010", Hoy.AddDays(-20), Hoy.AddDays(-2),  "USD", 3100.00m, 558.00m, 3658.00m, 0.00m,    3658.00m),
        // Extra: más historial para Alicorp
        new(5, 1, "F001", "00014870", Hoy.AddDays(-62), Hoy.AddDays(-47), "PEN", 3850.00m, 693.00m, 4543.00m, 4543.00m, 0.00m),
        new(6, 1, "F001", "00015105", Hoy.AddDays(-45), Hoy.AddDays(-30), "PEN", 2900.00m, 522.00m, 3422.00m, 3422.00m, 0.00m),
        new(7, 1, "F001", "00015611", Hoy.AddDays(-22), Hoy.AddDays(-7),  "PEN", 1500.00m, 270.00m, 1770.00m, 0.00m,    1770.00m),
        new(8, 1, "F001", "00014402", Hoy.AddDays(-90), Hoy.AddDays(-75), "USD", 2200.00m, 396.00m, 2596.00m, 2596.00m, 0.00m),
    ];

    // ============================================================
    // 9. Franjas horarias, excepciones y citas
    // ============================================================

    // DiaSemana ISO: lunes = 1 ... domingo = 7 (igual que la BD)
    public static int DiaSemana(DateTime fecha) => fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek;

    public record Franja(int IdFranjaHoraria, int DiaSemana, TimeSpan HoraInicio, TimeSpan HoraFin, int Capacidad);

    public record ExcepcionFranja(int IdExcepcion, int IdFranjaHoraria, DateTime Fecha, int Capacidad, string Motivo);

    public class Cita
    {
        public int IdCita { get; init; }
        public string Codigo => $"CIT-{IdCita:00000000}";        // columna calculada en la BD
        public int IdCliente { get; init; }
        public int IdUsuarioRegistro { get; init; }
        public int IdFranjaHoraria { get; init; }
        public DateTime Fecha { get; init; }
        public string TipoOperacion { get; init; } = "";        // Ingreso, Despacho
        public string Canal { get; init; } = "Portal";          // Portal, Correo, WhatsApp
        public string PlacaVehiculo { get; init; } = "";
        public string NombreConductor { get; init; } = "";
        public string LicenciaConductor { get; init; } = "";
        public string NombreEmpresaTransporte { get; init; } = "";
        public string Estado { get; set; } = "Pendiente";
        public string? MotivoRechazo { get; set; }
        public int? IdUsuarioRevisa { get; set; }
        public DateTime? FechaRevision { get; set; }
        public DateTime FechaRegistro { get; init; } = DateTime.Now;
    }

    // Lunes a viernes: 4 franjas; sábado: 2 franjas por la mañana; domingo: cerrado
    public static readonly List<Franja> Franjas = CrearFranjas();

    private static List<Franja> CrearFranjas()
    {
        var franjas = new List<Franja>();
        var id = 1;
        for (var dia = 1; dia <= 6; dia++)
        {
            franjas.Add(new(id++, dia, new(8, 0, 0),  new(10, 0, 0), 3));
            franjas.Add(new(id++, dia, new(10, 0, 0), new(12, 0, 0), 3));
            if (dia == 6) continue;
            franjas.Add(new(id++, dia, new(14, 0, 0), new(16, 0, 0), 2));
            franjas.Add(new(id++, dia, new(16, 0, 0), new(18, 0, 0), 2));
        }
        return franjas;
    }

    // Franja de un día a una hora (null si ese día no se atiende)
    public static Franja? FranjaDe(DateTime fecha, int hora) =>
        Franjas.FirstOrDefault(f => f.DiaSemana == DiaSemana(fecha) && f.HoraInicio.Hours == hora);

    // Ej. del script: mantenimiento de balanza → franja de la tarde cerrada dentro de 7 días
    public static readonly List<ExcepcionFranja> Excepciones = CrearExcepciones();

    private static List<ExcepcionFranja> CrearExcepciones()
    {
        var fecha = DateTime.Today.AddDays(7);
        var franja = FranjaDe(fecha, 14);
        return franja is null
            ? []
            : [new ExcepcionFranja(1, franja.IdFranjaHoraria, fecha, 0, "Mantenimiento preventivo de balanza y muelle 2")];
    }

    // Citas de prueba (se pueden aprobar, rechazar, atender o cancelar mientras la app corre)
    public static readonly List<Cita> Citas = CrearCitas();

    private static List<Cita> CrearCitas()
    {
        var hoy = DateTime.Today;
        var datos = new (int Cliente, int Usuario, DateTime Fecha, int Hora, string Tipo, string Canal, string Placa, string Conductor, string Estado)[]
        {
            (1, 3, hoy,            8,  "Despacho", "Portal",   "ABC-123", "Pedro Castillo", "Atendida"),
            (1, 3, hoy,            8,  "Ingreso",  "Portal",   "BXY-789", "Marco Soto",     "Aprobada"),
            (2, 4, hoy,            10, "Despacho", "Portal",   "C9K-456", "Raul Quispe",    "Aprobada"),
            (1, 3, hoy,            10, "Ingreso",  "Portal",   "D4M-901", "Jose Huaman",    "Pendiente"),
            (2, 2, hoy,            14, "Despacho", "Correo",   "F1T-222", "Mario Vargas",   "Aprobada"),
            (1, 2, hoy,            14, "Ingreso",  "WhatsApp", "W5R-888", "Cesar Acuna",    "Aprobada"),
            (1, 3, hoy.AddDays(1), 8,  "Despacho", "Portal",   "B7K-482", "Luis Paredes",   "Aprobada"),
            (2, 4, hoy.AddDays(1), 8,  "Ingreso",  "Portal",   "M1R-760", "Rosa Inga",      "Pendiente"),
            (1, 3, hoy.AddDays(2), 10, "Ingreso",  "Portal",   "C2M-915", "Jorge Salazar",  "Pendiente"),
            (1, 3, hoy.AddDays(-3), 10, "Despacho", "Portal",  "A9T-330", "Carlos Huaman",  "Atendida"),
            (1, 3, hoy.AddDays(-5), 14, "Ingreso",  "Portal",  "F3L-604", "Miguel Torres",  "Rechazada"),
        };

        var citas = new List<Cita>();
        foreach (var d in datos)
        {
            // Si ese día no hay atención (domingo), se usa el día siguiente
            var fecha = d.Fecha;
            var franja = FranjaDe(fecha, d.Hora) ?? FranjaDe(fecha = fecha.AddDays(1), d.Hora);
            if (franja is null) continue;

            var revisada = d.Estado != "Pendiente";
            citas.Add(new Cita
            {
                IdCita = citas.Count + 1,
                IdCliente = d.Cliente,
                IdUsuarioRegistro = d.Usuario,
                IdFranjaHoraria = franja.IdFranjaHoraria,
                Fecha = fecha,
                TipoOperacion = d.Tipo,
                Canal = d.Canal,
                PlacaVehiculo = d.Placa,
                NombreConductor = d.Conductor,
                LicenciaConductor = $"Q{4500000 + citas.Count * 13711}",
                NombreEmpresaTransporte = "Transportes Linea S.A.",
                Estado = d.Estado,
                MotivoRechazo = d.Estado == "Rechazada" ? "No hay muelle disponible para carga refrigerada ese día." : null,
                IdUsuarioRevisa = revisada ? 1 : null,
                FechaRevision = revisada ? fecha.AddDays(-1).AddHours(17) : null,
                FechaRegistro = fecha.AddDays(-2).AddHours(11),
            });
        }
        return citas;
    }
}
