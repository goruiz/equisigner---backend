namespace Equisigner.Features.Firmas.Solicitud.Reproceso.RegistrarReproceso;

/// <summary>Datos de entrada para registrar un reproceso de firma sobre una solicitud fallida.</summary>
public class RegistrarReprocesoSolicitudDto
{
    public required Guid SolicitudIdDependiente { get; set; }

    public required Guid EntidadId { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }
    public string? Mensaje { get; set; }
    public string? Trama { get; set; }
}
