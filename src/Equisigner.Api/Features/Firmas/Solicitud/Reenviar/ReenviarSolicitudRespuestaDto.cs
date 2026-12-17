namespace Equisigner.Features.Firmas.Solicitud.Reenviar;

/// <summary>Resultado del reenvio de una solicitud de firma.</summary>
public class ReenviarSolicitudRespuestaDto
{
    /// <summary>Identificador de la solicitud original.</summary>
    public Guid SolicitudId { get; set; }
    /// <summary>Indica que el servidor SMTP acepto el mensaje.</summary>
    public bool Enviado { get; set; }
    /// <summary>Fecha y hora de vigencia de la solicitud en Ecuador.</summary>
    public DateTime FechaVigencia { get; set; }
}
