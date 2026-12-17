#nullable enable

namespace Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;

/// <summary>Lo que se va a enviar: destino, configuración guardada, id del evento y cuerpo JSON exacto.</summary>
/// <param name="Url">URL del webhook (columna <c>Solicitud.WebhookUrl</c>).</param>
/// <param name="Configuracion">Configuración leída de <c>WebhookEnvio.Configuracion</c> (fila "Registro").</param>
/// <param name="IdEvento">Id del evento; igual en todos los reintentos (cabecera <c>X-Webhook-Id</c>).</param>
/// <param name="Evento">Evento notificado (cabecera <c>X-Webhook-Event</c>).</param>
/// <param name="Cuerpo">Payload JSON tal cual se envía y se firma.</param>
public sealed record EnvioWebhook(
    string Url,
    WebhookConfirmacionFirmaConfiguracion Configuracion,
    Guid IdEvento,
    EventoWebhook Evento,
    string Cuerpo);

/// <summary>Detalle de un intento de llamada al webhook (una fila de <c>Equisigner.WebhookEnvio</c>).</summary>
public sealed record IntentoEnvioWebhook(
    int Intento,
    DateTime FechaIntento,
    int DuracionMs,
    int? CodigoHttp,
    bool Exitoso,
    string? Error,
    string? RespuestaCuerpo,
    IReadOnlyDictionary<string, string> CabecerasEnviadas);

/// <summary>Resultado de un envío con todos sus intentos. Exitoso si algún intento respondió 2xx.</summary>
public sealed record ResultadoEnvioWebhook(bool Exitoso, IReadOnlyList<IntentoEnvioWebhook> Intentos);
