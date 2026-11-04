// ============================================================
// ConsultaTradicionalServiceFake
// Implementación de prueba de IConsultaTradicionalService.
// Lista en memoria con consultas de ejemplo de las últimas
// semanas. Lo que se registre se pierde al reiniciar la app.
// ============================================================

using PortalAutoatencion.Web.Models.Consultas;
using static PortalAutoatencion.Web.Services.Fake.DatosPrueba;

namespace PortalAutoatencion.Web.Services.Fake;

public class ConsultaTradicionalServiceFake : IConsultaTradicionalService
{
    // Registro en memoria: (Id, FechaSolicitud, IdCliente, Canal, TipoConsulta, IdUsuarioRegistro)
    private record Registro(int Id, DateTime FechaSolicitud, int IdCliente, string Canal, string TipoConsulta, int IdUsuarioRegistro);

    private static readonly List<Registro> Registros = CrearRegistros();

    public Task<List<ConsultaItem>> ObtenerAsync(FiltroConsultas filtro)
    {
        var consultas = Registros.AsEnumerable();

        if (filtro.Desde is not null) consultas = consultas.Where(r => r.FechaSolicitud.Date >= filtro.Desde.Value.Date);
        if (filtro.Hasta is not null) consultas = consultas.Where(r => r.FechaSolicitud.Date <= filtro.Hasta.Value.Date);
        if (filtro.IdCliente is not null) consultas = consultas.Where(r => r.IdCliente == filtro.IdCliente);
        if (!string.IsNullOrEmpty(filtro.Canal)) consultas = consultas.Where(r => r.Canal == filtro.Canal);
        if (!string.IsNullOrEmpty(filtro.Tipo)) consultas = consultas.Where(r => r.TipoConsulta == filtro.Tipo);

        var lista = consultas
            .OrderByDescending(r => r.FechaSolicitud)
            .Select(r => new ConsultaItem
            {
                IdSolicitud = r.Id,
                FechaSolicitud = r.FechaSolicitud,
                IdCliente = r.IdCliente,
                Cliente = Clientes.FirstOrDefault(c => c.IdCliente == r.IdCliente)?.NombreCliente ?? "",
                Canal = r.Canal,
                TipoConsulta = r.TipoConsulta,
                RegistradoPor = Usuarios.FirstOrDefault(u => u.IdUsuarioPortal == r.IdUsuarioRegistro) is { } u
                    ? $"{u.Nombres} {u.Apellidos}" : ""
            })
            .ToList();

        return Task.FromResult(lista);
    }

    // Todos los clientes: también los que aún no usan el portal
    public Task<List<ClienteConsulta>> ObtenerClientesAsync() =>
        Task.FromResult(Clientes
            .OrderBy(c => c.NombreCliente)
            .Select(c => new ClienteConsulta(c.IdCliente, c.NombreCliente))
            .ToList());

    public Task<ResultadoOperacion> RegistrarAsync(NuevaConsultaForm datos, int idUsuarioRegistro)
    {
        // 1. Datos completos y válidos
        if (Clientes.All(c => c.IdCliente != datos.IdCliente))
            return Resultado(ResultadoOperacion.Error("Elige el cliente."));
        if (!CanalConsulta.Todos.Contains(datos.Canal))
            return Resultado(ResultadoOperacion.Error("Elige el canal por el que consultó."));
        if (!TiposConsulta.Todos.Contains(datos.TipoConsulta))
            return Resultado(ResultadoOperacion.Error("Elige el tipo de consulta."));

        // 2. Fecha: hoy por defecto; no puede ser futura
        var fecha = datos.FechaSolicitud ?? DateTime.Now;
        if (fecha.Date > DateTime.Today)
            return Resultado(ResultadoOperacion.Error("La fecha de la consulta no puede ser futura."));

        // 3. Guardar
        var id = Registros.Count == 0 ? 1 : Registros.Max(r => r.Id) + 1;
        Registros.Add(new Registro(id, fecha, datos.IdCliente, datos.Canal!, datos.TipoConsulta!, idUsuarioRegistro));

        return Resultado(ResultadoOperacion.Ok("Se registró la consulta."));
    }

    private static Task<ResultadoOperacion> Resultado(ResultadoOperacion r) => Task.FromResult(r);

    // ------------------------------------------------------------
    // Consultas de ejemplo: (días atrás, hora, cliente, canal, tipo, usuario)
    // ------------------------------------------------------------
    private static List<Registro> CrearRegistros()
    {
        (int Dias, string Hora, int Cliente, string Canal, string Tipo, int Usuario)[] datos =
        [
            (24, "09:10", 1, CanalConsulta.WhatsApp, TiposConsulta.Existencias,  1),
            (22, "11:35", 2, CanalConsulta.Correo,   TiposConsulta.Facturacion,  1),
            (20, "15:20", 3, CanalConsulta.WhatsApp, TiposConsulta.Permanencia,  1),
            (18, "08:45", 1, CanalConsulta.Correo,   TiposConsulta.EstadoCuenta, 2),
            (15, "10:05", 1, CanalConsulta.WhatsApp, TiposConsulta.Permanencia,  1),
            (13, "16:40", 2, CanalConsulta.WhatsApp, TiposConsulta.Despachos,    2),
            (11, "09:30", 3, CanalConsulta.Correo,   TiposConsulta.Ingresos,     1),
            (9,  "12:15", 1, CanalConsulta.Correo,   TiposConsulta.Facturacion,  1),
            (7,  "08:20", 2, CanalConsulta.WhatsApp, TiposConsulta.Existencias,  1),
            (5,  "14:50", 3, CanalConsulta.WhatsApp, TiposConsulta.Permanencia,  1),
            (3,  "10:10", 1, CanalConsulta.Correo,   TiposConsulta.EstadoCuenta, 2),
            (2,  "17:25", 2, CanalConsulta.Correo,   TiposConsulta.Otros,        1),
            (1,  "09:55", 3, CanalConsulta.WhatsApp, TiposConsulta.Existencias,  1),
        ];

        var id = 1;
        return datos
            .Select(d => new Registro(id++, DateTime.Today.AddDays(-d.Dias).Add(TimeSpan.Parse(d.Hora)), d.Cliente, d.Canal, d.Tipo, d.Usuario))
            .ToList();
    }
}
