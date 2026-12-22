namespace Equisigner.Features.Firmas.Solicitud.RechazarSolicitud;

/// <summary>Respuesta al rechazar una solicitud: la nueva solicitud hija creada con estado Rechazado.</summary>
public class RechazarSolicitudRespuestaDto
{
    public required Guid Id { get; set; }

    /// <summary>Solicitud (o detalle de solicitud masiva) que se rechazo.</summary>
    public required Guid SolicitudOriginalId { get; set; }
    public required Guid EstadoId { get; set; }
    public required Guid EntidadId { get; set; }
    public Guid? SubEntidadId { get; set; }
    public required string Identificacion { get; set; }
    public required string MotivoRechazo { get; set; }
    public required DateTime FechaIngreso { get; set; }
    public required DateTime FechaVigencia { get; set; }
}
