
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Models;
using PortalAutoatencion.Web.Entities;

namespace PortalAutoatencion.Web.Services
{
    public record ReporteArchivo(string NombreArchivo, byte[] Contenido);
    public interface IReporteExcelService
    {
        Task<ReporteArchivo> GenerarAsync(ReporteProgramado rep, string nombreCliente, string ruc,
                                    DateTime fechaProgramada, DateTime fechaGeneracion, CancellationToken ct = default);
    }
}
