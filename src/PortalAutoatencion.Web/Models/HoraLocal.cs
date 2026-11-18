namespace PortalAutoatencion.Web.Models
{

    public static class HoraLocal
    {
        private static readonly TimeZoneInfo Zona = Buscar();

        private static TimeZoneInfo Buscar()
        {
            foreach (var id in new[] { "SA Pacific Standard Time", "America/Lima" })
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { /* probar el siguiente */ }
            }
            return TimeZoneInfo.CreateCustomTimeZone("Lima", TimeSpan.FromHours(-5), "Lima", "Lima");
        }

        public static DateTime Ahora() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zona);
    }
}
