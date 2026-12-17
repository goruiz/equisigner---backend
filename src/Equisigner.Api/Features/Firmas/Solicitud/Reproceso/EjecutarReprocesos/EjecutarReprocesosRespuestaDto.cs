namespace Equisigner.Features.Firmas.Solicitud.Reproceso.EjecutarReprocesos;

/// <summary>
/// Resultado de la ejecucion masiva de reprocesos pendientes, equivalente al legacy
/// <c>Reprocesos.Ejecutar()</c> (Modelos/Reprocesos.cs).
/// </summary>
public class EjecutarReprocesosRespuestaDto
{
    public required int TotalProcesados { get; set; }
    public required int TotalEnviados { get; set; }
    public required int TotalFallidos { get; set; }
}
