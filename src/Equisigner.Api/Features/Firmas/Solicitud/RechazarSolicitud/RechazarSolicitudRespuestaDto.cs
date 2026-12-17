namespace Equisigner.Features.Firmas.Solicitud.RechazarSolicitud;

/// <summary>Respuesta al rechazar una solicitud: datos de la nueva solicitud hija creada con estado Rechazado.</summary>
public class RechazarSolicitudRespuestaDto
{
    public required Guid Id { get; set; }
    public required Guid IdDependiente { get; set; }
    public required string Identificacion { get; set; }
    public required string MotivoRechazo { get; set; }
    public required DateTime FechaIngreso { get; set; }
    public required DateTime FechaVigencia { get; set; }
}
