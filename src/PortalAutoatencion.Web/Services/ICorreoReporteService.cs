namespace PortalAutoatencion.Web.Services
{
    public interface ICorreoReporteService
    {
        Task EnviarAsync(IEnumerable<string> para, string asunto, string cuerpoHtml,
                     string nombreArchivo, byte[] contenido, CancellationToken ct = default);
        Task EnviarSinAdjuntoAsync(IEnumerable<string> para, string asunto, string cuerpoHtml, CancellationToken ct = default);

    }
}
