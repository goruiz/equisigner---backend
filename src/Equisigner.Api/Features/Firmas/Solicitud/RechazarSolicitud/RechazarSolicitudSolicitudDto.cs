namespace Equisigner.Features.Firmas.Solicitud.RechazarSolicitud;

/// <summary>Datos de entrada para rechazar una solicitud existente registrando el motivo.</summary>
public class RechazarSolicitudSolicitudDto
{
    /// <summary>Id de la solicitud, o del SolicitudDetalle si es masiva, que se rechaza.</summary>
    public required Guid SolicitudId { get; set; }

    /// <summary>Entidad de firma de la solicitud original; debe coincidir con la registrada.</summary>
    public required Guid EntidadId { get; set; }

    /// <summary>Sub-entidad de firma (opcional).</summary>
    public Guid? SubEntidadId { get; set; }
    public string? Codigo { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }
    public required string Celular { get; set; }
    public required string MotivoRechazo { get; set; }
    public string? Usuario { get; set; }
}
