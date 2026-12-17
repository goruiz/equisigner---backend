namespace Equisigner.Features.Firmas.Redireccion.EnviarRedireccionSolicitud;

/// <summary>
/// Datos minimos requeridos para ejecutar el callback de redireccion (equivalente al legacy
/// <c>Redireccion.Enviar</c>) hacia la <c>UrlRedireccion</c> configurada en la Aplicacion asociada
/// a la Entidad de la solicitud.
/// </summary>
public class EnviarRedireccionSolicitudSolicitudDto
{
    public required Guid SolicitudId { get; set; }
    public required Guid EntidadId { get; set; }
    public required string Identificacion { get; set; }
    public string? Codigo { get; set; }

    /// <summary>Identificador unico de la solicitud en el sistema (IdDependiente en legacy).</summary>
    public required Guid IdDependiente { get; set; }

    /// <summary>Resultado del evento que origina la redireccion (ej. "Enviado", "Signed", "Rejected").</summary>
    public required string Resultado { get; set; }
}
