namespace Equisigner.Features.Firmas.Solicitud.FallarSolicitud;

/// <summary>Datos de entrada para registrar una firma fallida.</summary>
public class FallarSolicitudSolicitudDto
{
    /// <summary>Solicitud original cuya firma fallo.</summary>
    public required Guid SolicitudId { get; set; }

    /// <summary>Identificador de la entidad de firma.</summary>
    public required Guid EntidadId { get; set; }
    public string? Codigo { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }
    public required string Celular { get; set; }
    public string? Error { get; set; }
}
