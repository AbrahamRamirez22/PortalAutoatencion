namespace PortalAutoatencion.Web.Models.Citas;

public static class HoraPeru
{
    private static readonly TimeZoneInfo Zona = ResolverZona();

    public static DateTime Ahora => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zona);
    public static DateTime Hoy => Ahora.Date;

    private static TimeZoneInfo ResolverZona()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Lima");
        }
    }
}