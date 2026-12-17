namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMasiva;

/// <summary>
/// Resumen del procesamiento masivo de creacion de solicitudes, equivalente al
/// <c>ViewModels.ResultadoGenerarMasivo</c> del legacy.
/// </summary>
public class CrearSolicitudMasivaRespuestaDto
{
    public int Exitosos { get; set; }
    public int Fallidos { get; set; }
    public required List<CrearSolicitudMasivaItemResultadoDto> Resultados { get; set; } = [];
}
