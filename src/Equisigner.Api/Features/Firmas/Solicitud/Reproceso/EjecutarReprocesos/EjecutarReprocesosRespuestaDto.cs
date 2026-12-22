namespace Equisigner.Features.Firmas.Solicitud.Reproceso.EjecutarReprocesos;

/// <summary>
/// Resultado de la ejecucion masiva de reprocesos pendientes.
/// </summary>
public class EjecutarReprocesosRespuestaDto
{
    public required int TotalProcesados { get; set; }
    public required int TotalEnviados { get; set; }
    public required int TotalFallidos { get; set; }
}
