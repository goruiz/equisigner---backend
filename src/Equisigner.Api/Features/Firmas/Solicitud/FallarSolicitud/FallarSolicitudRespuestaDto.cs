namespace Equisigner.Features.Firmas.Solicitud.FallarSolicitud;

/// <summary>Respuesta al registrar una firma fallida: datos de la nueva solicitud hija creada con estado Fallido.</summary>
public class FallarSolicitudRespuestaDto
{
    public required Guid Id { get; set; }
    public required Guid IdDependiente { get; set; }
    public required string Identificacion { get; set; }
    public required string MotivoRechazo { get; set; }
    public required DateTime FechaIngreso { get; set; }
    public required DateTime FechaVigencia { get; set; }
}
