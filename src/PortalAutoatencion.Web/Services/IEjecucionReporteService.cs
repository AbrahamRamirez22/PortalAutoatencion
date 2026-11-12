namespace PortalAutoatencion.Web.Services
{
    public record ResultadoCiclo(int Creadas, int Enviadas, int Fallidas, int Incumplidas);
    public interface IEjecucionReporteService
    {
        Task<ResultadoCiclo> EjecutarCicloAsync(CancellationToken ct = default);
        Task<(bool Ok, string Mensaje)> EnviarAhoraAsync(int idEjecucionReporte, int? idUsuarioPortal, CancellationToken ct = default);
    }
}
