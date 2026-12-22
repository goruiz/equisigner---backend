namespace Equisigner.Features.Firmas.Solicitud.FallarSolicitud;

/// <summary>Respuesta al registrar una firma fallida: la nueva solicitud hija creada con estado Fallido.</summary>
public class FallarSolicitudRespuestaDto
{
    public required Guid Id { get; set; }

    /// <summary>Solicitud cuya firma fallo.</summary>
    public required Guid SolicitudOriginalId { get; set; }
    public required string Identificacion { get; set; }
    public required string Error { get; set; }
    public required DateTime FechaIngreso { get; set; }
    public required DateTime FechaVigencia { get; set; }
}
