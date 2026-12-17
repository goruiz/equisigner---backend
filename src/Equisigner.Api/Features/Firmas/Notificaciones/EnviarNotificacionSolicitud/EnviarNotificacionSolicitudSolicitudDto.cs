namespace Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;

/// <summary>Datos requeridos para notificar por correo la creacion de una solicitud de firma.</summary>
public class EnviarNotificacionSolicitudSolicitudDto
{
    public required Guid SolicitudId { get; set; }
    public required Guid EntidadId { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }

    /// <summary>Responsables que reciben un correo separado de notificacion (tipo 6) o confirmacion (tipo 7), nunca una copia del correo al firmante.</summary>
    public string? EmailNotificantes { get; set; }
    public string? Codigo { get; set; }
    public required string UrlFirma { get; set; }

    /// <summary>
    /// Identificador de la plantilla en el catalogo de credenciales a utilizar. Por defecto
    /// se usa la plantilla de creacion de solicitud ("PLANTILLACORREOELECTRONICOSOLICITUD").
    /// </summary>
    public string IdentificadorPlantilla { get; set; } = "PLANTILLACORREOELECTRONICOSOLICITUD";

    /// <summary>
    /// Equivalente a <c>lstArchivos</c> del legacy <c>Notificaciones.EnviarCorreoElectronico</c>:
    /// documentos firmados a adjuntar en el correo (solo aplica para la plantilla de "firmado
    /// exitosamente", tipo 2 del legacy).
    /// </summary>
    public List<byte[]>? Archivos { get; set; }
}
