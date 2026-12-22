namespace Equisigner.Features.Firmas.Solicitud.AnularSolicitud;

/// <summary>Datos de entrada para anular una solicitud puntual por su Id.</summary>
public class AnularSolicitudGuidSolicitudDto
{
    public required Guid SolicitudId { get; set; }
}
