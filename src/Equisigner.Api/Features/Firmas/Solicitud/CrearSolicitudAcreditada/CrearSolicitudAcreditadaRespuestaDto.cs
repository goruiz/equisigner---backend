namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudAcreditada;

/// <summary>Respuesta de la creacion de una solicitud de firma certificada (acreditada).</summary>
public class CrearSolicitudAcreditadaRespuestaDto
{
    public required Guid Id { get; set; }
    public required string Identificacion { get; set; }
    public string? UrlFirma { get; set; }
    public string? RequestId { get; set; }
}
