namespace PortalAutoatencion.Web.Services.Reporte
{
    public class SmtpSettings
    {
        public string Servidor { get; set; } = "";
        public int Puerto { get; set; } = 465;
        // Auto | StartTls | SslOnConnect  (587 → StartTls, 465 → SslOnConnect)
        public string Seguridad { get; set; } = "SslOnConnect";
        public string Usuario { get; set; } = "";
        public string Password { get; set; } = "";
        public string Remitente { get; set; } = "";
        public string NombreRemitente { get; set; } = "Portal de Autoatención";
    }

    public class ReportesSettings
    {
        public string CronKey { get; set; } = "";               // valor esperado en la cabecera X-Cron-Key
        public string RutaArchivos { get; set; } = "App_Data/reportes";

        public int HoraInicioAlertas { get; set; } = 0;   // las alertas salen desde esta hora de Lima 8pm
        public string? CorreoPruebas { get; set; }        // si tiene valor, TODAS las alertas van solo a este correo
    }

    /// <summary>Hora de Lima (UTC-5). Todas las fechas del módulo se guardan con esta hora, no la del servidor.</summary>
   /* public static class HoraLocal
    {
        private static readonly TimeZoneInfo Zona = Buscar();

        private static TimeZoneInfo Buscar()
        {
            foreach (var id in new[] { "SA Pacific Standard Time", "America/Lima" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); } 
                catch {  }
            }
            return TimeZoneInfo.CreateCustomTimeZone("Lima", TimeSpan.FromHours(-5), "Lima", "Lima");
        }

        public static DateTime Ahora() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zona);
    }*/

}
