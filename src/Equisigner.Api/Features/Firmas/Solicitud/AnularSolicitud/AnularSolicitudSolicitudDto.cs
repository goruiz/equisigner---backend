namespace Equisigner.Features.Firmas.Solicitud.AnularSolicitud;

/// <summary>
/// Parametros (query string) para anular la ultima solicitud vigente de un cliente en una Entidad,
/// equivalente al legacy <c>Solicitud.Anular(string identificacion, long entidadId, long? subEntidadId)</c>.
/// </summary>
public class AnularSolicitudSolicitudDto
{
    public required string Identificacion { get; set; }

    /// <summary>Identificador legacy (long) de la Entidad; se resuelve internamente al Guid destino via IdLegacy.</summary>
    public required long EntidadId { get; set; }

    /// <summary>Identificador legacy (long) de la SubEntidad (opcional); se resuelve al Guid destino via IdLegacy.</summary>
    public long? SubEntidadId { get; set; }
}
