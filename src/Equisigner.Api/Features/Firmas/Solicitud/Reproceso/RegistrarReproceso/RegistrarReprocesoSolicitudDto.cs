namespace Equisigner.Features.Firmas.Solicitud.Reproceso.RegistrarReproceso;

/// <summary>Datos de entrada para registrar un reproceso de firma sobre una solicitud fallida.</summary>
public class RegistrarReprocesoSolicitudDto
{
    public required Guid SolicitudIdDependiente { get; set; }

    /// <summary>Identificador legacy (long) de la Entidad; se resuelve internamente al Guid destino via IdLegacy.</summary>
    public required long EntidadId { get; set; }
    public Guid EstadoId { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }
    public string? Mensaje { get; set; }
    public string? Trama { get; set; }
}
