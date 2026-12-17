namespace Equisigner.Features.Firmas.Solicitud.FallarSolicitud;

/// <summary>
/// Datos de entrada para registrar una firma fallida, equivalente al legacy
/// <c>ViewModels.ErrorFirma</c> consumido por <c>Solicitud.Fallida</c>.
/// </summary>
public class FallarSolicitudSolicitudDto
{
    /// <summary>Guid dependiente de toda la transaccion (solicitud original que fallo al firmar).</summary>
    public required Guid Guid { get; set; }

    /// <summary>Identificador legacy (long) de la Entidad; se resuelve internamente al Guid destino via IdLegacy.</summary>
    public required long EntidadId { get; set; }
    public string? Codigo { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }
    public required string Celular { get; set; }
    public string? Error { get; set; }
}
