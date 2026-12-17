#nullable enable

namespace Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;

/// <summary>
/// Configuración opcional del webhook que EquiSigner invoca cuando la solicitud cambia de estado
/// (por ahora solo al completarse la firma). Se recibe en el DTO de crear solicitud y se guarda en
/// el registro Guardado de la Solicitud. Requerimiento Smart Insurance Hub (2026-12).
/// </summary>
/// <example>
/// { "url": "https://receptor.ejemplo.com/webhooks/equisigner", "autenticacion": "Hmac",
///   "secret": "secret-compartido-123", "eventos": ["SolicitudFirmada"], "referenciaExterna": "TRAMITE-0001" }
/// </example>
public class WebhookConfirmacionFirmaDto
{
    /// <summary>URL absoluta http/https que recibirá el POST. Máximo 2000 caracteres.</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Cómo se autentica EquiSigner ante el receptor. Opcional: si no se envía, no se guarda y al
    /// enviar el webhook se usa <see cref="TipoAutenticacionWebhook.Hmac"/>.
    /// </summary>
    public TipoAutenticacionWebhook? Autenticacion { get; set; }

    /// <summary>
    /// Secret compartido con el receptor. Opcional: si no se envía, el webhook sale sin firma ni secret.
    /// </summary>
    public string? Secret { get; set; }

    /// <summary>
    /// Eventos que se notifican. Opcional: si se omite, no se guarda y se notifica solo
    /// <see cref="EventoWebhook.SolicitudFirmada"/>.
    /// </summary>
    public List<EventoWebhook>? Eventos { get; set; }

    /// <summary>
    /// Identificador del sistema origen (trámite, póliza…). Se devuelve sin cambios en el payload
    /// del webhook para que el receptor relacione la notificación. Opcional.
    /// </summary>
    public string? ReferenciaExterna { get; set; }

    /// <summary>Cabeceras adicionales que se envían en cada llamada al webhook.</summary>
    public CabecerasWebhookDto? Cabeceras { get; set; }
}
