namespace Equisigner.Features.Firmas.Solicitud.EnviarSolicitudDetalle;

/// <summary>Detalle de solicitud (firmante) al que se envió la solicitud de firma.</summary>
public class EnviarSolicitudDetalleRespuestaDto
{
    public Guid Id { get; set; }
    public Guid? SolicitudId { get; set; }
    public string? Email { get; set; }
    public int? Orden { get; set; }
}
