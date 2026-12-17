using System.Runtime.InteropServices;

namespace Equisigner.Core.Utilitarios;

/// <summary>
/// Utilitario para obtener la fecha y hora actual en la zona horaria de Ecuador continental (UTC-5).
/// Detecta automáticamente el sistema operativo para usar el identificador de zona correcto.
/// </summary>
public static class FechaEcuador
{
    private const string IdIana = "America/Guayaquil";
    private const string IdWindows = "SA Pacific Standard Time";

    /// <summary>Zona horaria de Ecuador continental (UTC-5), sin horario de verano.</summary>
    public static readonly TimeZoneInfo ZonaHoraria = CargarZonaHoraria();

    /// <summary>Fecha y hora actual en Ecuador continental (UTC-5).</summary>
    public static DateTime Ahora => ConvertirDesdeUtc(DateTime.UtcNow);

    /// <summary>Convierte una fecha UTC a la hora local de Ecuador continental.</summary>
    public static DateTime ConvertirDesdeUtc(DateTime fechaUtc) =>
        TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(fechaUtc, DateTimeKind.Utc),
            ZonaHoraria);

    private static TimeZoneInfo CargarZonaHoraria()
    {
        var esWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
        var idPrincipal = esWindows ? IdWindows : IdIana;
        var idFallback = esWindows ? IdIana : IdWindows;

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(idPrincipal);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById(idFallback);
        }
    }
}
