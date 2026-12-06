using Microsoft.EntityFrameworkCore;
using MimeKit.Cryptography;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Entities;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Models.Reportes;
using PortalAutoatencion.Web.Services.Reporte;
using System.Net.Mail;

namespace PortalAutoatencion.Web.Services.Sql
{
    public class ReporteProgramadoServiceSql : IReporteProgramadoService
    {
        private readonly PortalDbContext _db;
        private readonly IBitacoraService _bitacoraService;
        public ReporteProgramadoServiceSql(PortalDbContext db, IBitacoraService bitacoraService)
        {
            _db = db;
            _bitacoraService = bitacoraService;
        }


        public async Task<List<ReporteItem>> ObtenerAsync(int? idCliente = null)
        {
            return await _db.ReporteProgramados
                .Where(r => idCliente == null || r.IdCliente == idCliente)
                .OrderBy(r => r.IdClienteNavigation.NombreCliente)
                .ThenBy(r => r.TipoReporte)
                .Select(r => new ReporteItem
                {
                    IdReporteProgramado = r.IdReporteProgramado,
                    IdCliente = r.IdCliente,
                    Cliente = r.IdClienteNavigation.NombreCliente,
                    TipoReporte = r.TipoReporte,
                    Frecuencia = r.Frecuencia,
                    DiaEjecucion = r.DiaEjecucion,
                    HoraEjecucion = r.HoraEjecucion.ToTimeSpan(),
                    ToleranciaMinutos = r.ToleranciaMinutos,
                    CorreosDestinatarios = r.CorreosDestinatarios,
                    Activo = r.IsActivo,
                    Ejecuciones = r.EjecucionReportes
                        .OrderByDescending(e => e.FechaEnvio)
                        .Select(e => new EjecucionItem
                        {
                            FechaLimite = e.FechaLimite,
                            FechaEnvio = e.FechaEnvio,
                            Estado = e.Estado,
                            MensajeError = e.MensajeError
                        })
                        .ToList()
                })
                .ToListAsync();
        }

        public Task<List<ClienteReporte>> ObtenerClientesAsync()
        {
            return _db.Clientes
                .Where(c => c.IsPortalActivo)
                .OrderBy(c => c.NombreCliente)
                .Select(c => new ClienteReporte(c.IdCliente, c.NombreCliente))
                .ToListAsync();
        }
        public async Task<ResultadoOperacion> CambiarEstadoAsync(int idReporteProgramado, bool activo)
        {
            var reporte = await _db.ReporteProgramados.Include(x=> x.IdClienteNavigation).FirstOrDefaultAsync(r => r.IdReporteProgramado == idReporteProgramado);
            if (reporte == null)
                return await Task.FromResult(ResultadoOperacion.Error("Reporte no encontrado."));
            reporte.IsActivo = activo;
            await _db.SaveChangesAsync();
            //
            string msj = activo ? $"Se activó el reporte {reporte.IdReporteProgramado} programado para {reporte.IdClienteNavigation.NombreCliente}" : $"Se desactivó el reporte {reporte.IdReporteProgramado} programado para {reporte.IdClienteNavigation.NombreCliente}.";
            //registrar bitacora
            await _bitacoraService.CrearBitacoraAsync("Cambiar Estado Programa", "Reporte Programado", "ReporteProgramado", reporte.IdReporteProgramado.ToString(), "Exitoso", msj);
            //
            return await Resultado(ResultadoOperacion.Ok(msj));
        }

        public async Task<ResultadoOperacion> CrearAsync(NuevoReporteForm datos)
        {
            // 1. Datos completos y válidos
            var cliente = await _db.Clientes.FirstOrDefaultAsync(c => c.IdCliente == datos.IdCliente && c.IsPortalActivo);
            if (cliente is null)
                return await Resultado(ResultadoOperacion.Error("Elige el cliente."));
            if (!TiposReporte.Todos.Contains(datos.TipoReporte))
                return await Resultado(ResultadoOperacion.Error("Elige el tipo de reporte."));
            if (!FrecuenciaReporte.Todas.Contains(datos.Frecuencia))
                return await Resultado(ResultadoOperacion.Error("Elige la frecuencia."));

            // Mensual: del 1 al 28 (todos los meses tienen esos días). Semanal: lunes (1) a domingo (7).
            var maxDia = datos.Frecuencia == FrecuenciaReporte.Mensual ? 28 : 7;
            if (datos.DiaEjecucion < 1 || datos.DiaEjecucion > maxDia)
                return await Resultado(ResultadoOperacion.Error(datos.Frecuencia == FrecuenciaReporte.Mensual
                    ? "El día del mes debe estar entre 1 y 28."
                    : "Elige el día de la semana."));
            if (datos.HoraEjecucion is null)
                return await Resultado(ResultadoOperacion.Error("Ingresa la hora de envío."));
            if (datos.ToleranciaMinutos is < 0 or > 1440)
                return await Resultado(ResultadoOperacion.Error("La tolerancia debe estar entre 0 y 1440 minutos."));

            // 2. Correos: uno o varios separados por ; (máx. 500 caracteres en la BD)
            var correos = (datos.CorreosDestinatarios ?? "")
                .Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(c => c.ToLower())
                .Distinct()
                .ToList();
            if (correos.Count == 0)
                return await Resultado(ResultadoOperacion.Error("Ingresa al menos un correo."));
            var invalido = correos.FirstOrDefault(c => !MailAddress.TryCreate(c, out var m) || m.Address != c);
            if (invalido is not null)
                return await Resultado(ResultadoOperacion.Error($"El correo \"{invalido}\" no es válido."));
            var texto = string.Join(";", correos);
            if (texto.Length > 500)
                return await Resultado(ResultadoOperacion.Error("Hay demasiados correos (máx. 500 caracteres)."));

            // 3. No repetir el mismo tipo de reporte para el mismo cliente
            if (_db.ReporteProgramados.Any(r => r.IdCliente == cliente.IdCliente && r.TipoReporte == datos.TipoReporte))
                return await Resultado(ResultadoOperacion.Error($"{cliente.NombreCliente} ya tiene un reporte de {datos.TipoReporte}."));

            // 4. Guardar
            var reporte = new Entities.ReporteProgramado
            {
                IdCliente = cliente.IdCliente,
                TipoReporte = datos.TipoReporte!,
                Frecuencia = datos.Frecuencia!,
                DiaEjecucion = (byte)datos.DiaEjecucion,
                HoraEjecucion = TimeOnly.FromTimeSpan(datos.HoraEjecucion.Value),
                ToleranciaMinutos = datos.ToleranciaMinutos,
                CorreosDestinatarios = texto,
                IsActivo = true,
                FechaRegistro=HoraLocal.Ahora()
            };
            try
            {
                _db.ReporteProgramados.Add(reporte);
                _db.SaveChanges();
                var msj = $"Se programó el reporte de {reporte.TipoReporte} para {cliente.NombreCliente}.";
                //registrar bitacora
                await _bitacoraService.CrearBitacoraAsync("Crear Programa","Reporte Programado","ReporteProgramado",reporte.IdReporteProgramado.ToString(),"Exitoso",msj);
                return await Resultado(ResultadoOperacion.Ok(msj));
            } catch (Exception ex)
            {
                //registrar bitacora
                await _bitacoraService.CrearBitacoraAsync("Crear Programa", "Reporte Programado", "ReporteProgramado", "", "Fallido", $"Error al crear el programa de reporte {reporte.TipoReporte} para {cliente.NombreCliente}: {ex.Message}");
                return await Resultado(ResultadoOperacion.Error($"Error al guardar el reporte: {ex.Message}"));
            }

        }
        private static Task<ResultadoOperacion> Resultado(ResultadoOperacion r) => Task.FromResult(r);
    }
}
