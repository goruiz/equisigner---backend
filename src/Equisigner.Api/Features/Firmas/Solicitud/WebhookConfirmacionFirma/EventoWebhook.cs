namespace Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;

/// <summary>
/// Eventos de la solicitud que se pueden notificar por webhook. Viaja como texto en el JSON.
/// Por ahora solo se implementa <see cref="SolicitudFirmada"/>; los demás quedan reservados en el
/// contrato y el validador los rechaza hasta que se implementen.
/// </summary>
public enum EventoWebhook
{
    /// <summary>El firmante completó la firma de la solicitud.</summary>
    SolicitudFirmada = 1,

    /// <summary>Reservado: el firmante rechazó la solicitud.</summary>
    SolicitudRechazada = 2,

    /// <summary>Reservado: la solicitud venció sin firmarse.</summary>
    SolicitudExpirada = 3,
}
