namespace Equisigner.Features.Firmas.Solicitud.AnularSolicitud;

/// <summary>
/// Datos de entrada para anular una solicitud puntual por su Id, equivalente al legacy
/// <c>Solicitud.AnularGuid(Guid guid)</c>.
/// </summary>
public class AnularSolicitudGuidSolicitudDto
{
    public required Guid Guid { get; set; }
}
