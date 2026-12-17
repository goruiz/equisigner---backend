namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMasiva;

/// <summary>Resultado individual de la creacion de un SolicitudDetalle dentro del lote masivo.</summary>
public class CrearSolicitudMasivaItemResultadoDto
{
    public string? Identificacion { get; set; }
    public bool Exitoso { get; set; }
    public CrearSolicitudMasivaDetalleRespuestaDto? Solicitud { get; set; }
    public string? Mensaje { get; set; }
}
