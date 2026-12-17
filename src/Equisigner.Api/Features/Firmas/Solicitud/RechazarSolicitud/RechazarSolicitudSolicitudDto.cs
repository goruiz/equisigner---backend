namespace Equisigner.Features.Firmas.Solicitud.RechazarSolicitud;

/// <summary>
/// Datos de entrada para rechazar una solicitud existente, equivalente al legacy
/// <c>ViewModels.RechazarDocumento</c> consumido por <c>Solicitud.Rechazar</c>.
/// </summary>
public class RechazarSolicitudSolicitudDto
{
    /// <summary>Id de la solicitud, o del SolicitudDetalle si es masiva, que se rechaza (IdDependiente del nuevo registro hijo).</summary>
    public required Guid Guid { get; set; }

    /// <summary>Identificador numerico de la entidad en el sistema legacy.</summary>
    public long? Entidad { get; set; }
    /// <summary>Alias numerico admitido por versiones anteriores del endpoint.</summary>
    public long? EntidadId { get; set; }
    /// <summary>Identificador Guid de la entidad en el sistema actual.</summary>
    public Guid? EntidadGuid { get; set; }
    /// <summary>Identificador numerico legacy de la subentidad; cero equivale a no informarla.</summary>
    public long? SubEntidadId { get; set; }
    public string? Codigo { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }
    public required string Celular { get; set; }
    public required string MotivoRechazo { get; set; }
    public string? Usuario { get; set; }
}
