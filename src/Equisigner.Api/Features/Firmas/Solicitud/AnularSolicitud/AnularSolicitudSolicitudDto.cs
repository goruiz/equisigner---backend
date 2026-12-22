namespace Equisigner.Features.Firmas.Solicitud.AnularSolicitud;

/// <summary>Parametros (query string) para anular la ultima solicitud vigente de un cliente en una entidad.</summary>
public class AnularSolicitudSolicitudDto
{
    public required string Identificacion { get; set; }

    /// <summary>Identificador de la entidad de firma.</summary>
    public required Guid EntidadId { get; set; }

    /// <summary>Identificador de la sub-entidad de firma (opcional).</summary>
    public Guid? SubEntidadId { get; set; }
}
