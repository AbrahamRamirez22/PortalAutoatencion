using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Win32;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Consultas;
using System.Reflection.Metadata.Ecma335;
using static PortalAutoatencion.Web.Services.Fake.DatosPrueba;

namespace PortalAutoatencion.Web.Services.Sql
{
    public class ConsultaTradicionalServiceSql : IConsultaTradicionalService
    {
        private readonly PortalDbContext _db;
        private readonly IBitacoraService _bitacoraService;
        public ConsultaTradicionalServiceSql(PortalDbContext db, IBitacoraService bitacoraService)
        {
            _db = db;
            _bitacoraService = bitacoraService;
        }


        public async Task<List<ConsultaItem>> ObtenerAsync(FiltroConsultas filtro)
        {
            var consultas = _db.SolicitudConsultaTradicionals
                .AsNoTracking()
                .AsQueryable();

            if (filtro.Desde is not null)
            {
                var desde = filtro.Desde.Value.Date;
                consultas = consultas.Where(r => r.FechaSolicitud >= desde);
            }

            if (filtro.Hasta is not null)
            {
                var hasta = filtro.Hasta.Value.Date.AddDays(1);
                consultas = consultas.Where(r => r.FechaSolicitud < hasta);
            }

            if (filtro.IdCliente is not null)
            {
                consultas = consultas.Where(r => r.IdCliente == filtro.IdCliente);
            }

            if (!string.IsNullOrWhiteSpace(filtro.Canal))
            {
                consultas = consultas.Where(r => r.Canal == filtro.Canal);
            }

            if (!string.IsNullOrWhiteSpace(filtro.Tipo))
            {
                consultas = consultas.Where(r => r.TipoConsulta == filtro.Tipo);
            }

            return await consultas
                .OrderByDescending(r => r.FechaSolicitud)
                .Select(r => new ConsultaItem
                {
                    IdSolicitud = r.IdSolicitudConsultaTradicional,
                    FechaSolicitud = r.FechaSolicitud,
                    IdCliente = r.IdCliente,
                    Cliente = r.IdClienteNavigation.NombreCliente,
                    Canal = r.Canal,
                    TipoConsulta = r.TipoConsulta,
                    RegistradoPor =
                        r.IdUsuarioRegistroNavigation.Nombres + " " +
                        r.IdUsuarioRegistroNavigation.Apellidos
                })
                .ToListAsync();
        }

        public async Task<List<ClienteConsulta>> ObtenerClientesAsync() =>
            await _db.Clientes
            .AsNoTracking()
            .OrderBy(c => c.NombreCliente)
            .Select(c => new ClienteConsulta(c.IdCliente, c.NombreCliente))
            .ToListAsync();

        public async Task<ResultadoOperacion> RegistrarAsync(NuevaConsultaForm datos, int idUsuarioRegistro)
        {
            // 1. Datos completos y válidos
            if (!await _db.Clientes.AnyAsync(c => c.IdCliente == datos.IdCliente))
                return await Resultado(ResultadoOperacion.Error("Elige el cliente."));
            if (!CanalConsulta.Todos.Contains(datos.Canal))
                return await Resultado(ResultadoOperacion.Error("Elige el canal por el que consultó."));
            if (!TiposConsulta.Todos.Contains(datos.TipoConsulta))
                return await Resultado(ResultadoOperacion.Error("Elige el tipo de consulta."));
            if (!await _db.UsuarioPortals.AnyAsync(u => u.IdUsuarioPortal == idUsuarioRegistro && u.IsActivo))
                return ResultadoOperacion.Error("El usuario no es válido.");

            // 2. Fecha: hoy por defecto; no puede ser futura
            var fecha = datos.FechaSolicitud ?? HoraLocal.Ahora();
            if (fecha.Date > HoraLocal.Ahora().Date)
                return await Resultado(ResultadoOperacion.Error("La fecha de la consulta no puede ser futura."));

            // 3. Guardar
            //var consultas = _db.SolicitudConsultaTradicionals;
            var consulta = new SolicitudConsultaTradicional
            {
                FechaSolicitud = fecha,
                IdCliente = datos.IdCliente,
                Canal = datos.Canal!,
                TipoConsulta = datos.TipoConsulta!,
                IdUsuarioRegistro = idUsuarioRegistro
            };
            _db.SolicitudConsultaTradicionals.Add(consulta);

            await _db.SaveChangesAsync();
            //
            //
            await _bitacoraService.CrearBitacoraAsync("Registrar Consulta Tradicional", "Registrar Consultas", "SolicitudConsultaTradicional", consulta.IdSolicitudConsultaTradicional.ToString(), "Exitoso", $"Consulta {consulta.IdSolicitudConsultaTradicional} registrada");
            //
            //
            return await Resultado(ResultadoOperacion.Ok("Se registró la consulta."));
        }
        private static Task<ResultadoOperacion> Resultado(ResultadoOperacion r) => Task.FromResult(r);
    }
}
