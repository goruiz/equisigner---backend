namespace Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;

/// <summary>Envio de notificaciones con confirmacion o error.</summary>
public interface IEnvioNotificacionSolicitud
{
    /// <summary>Envia la notificacion y propaga cualquier fallo.</summary>
    Task EnviarConConfirmacionAsync(EnviarNotificacionSolicitudSolicitudDto solicitud, CancellationToken cancellationToken = default);
}
