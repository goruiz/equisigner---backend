namespace Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;

/// <summary>
/// Forma en que EquiSigner se autentica ante el receptor del webhook. Viaja como texto en el JSON
/// (JsonStringEnumConverter registrado globalmente).
/// </summary>
public enum TipoAutenticacionWebhook
{
    /// <summary>Sin autenticación (solo recomendable en pruebas).</summary>
    Ninguna = 0,

    /// <summary>El secret viaja en claro en la cabecera <c>X-Webhook-Secret</c>.</summary>
    Secret = 1,

    /// <summary>
    /// Firma HMAC-SHA256 del cuerpo en <c>X-Webhook-Signature</c>
    /// (<c>sha256=hex(HMAC(secret, timestamp + "." + cuerpo))</c>).
    /// </summary>
    Hmac = 2,

    /// <summary>Envía la firma HMAC y también el secret en claro.</summary>
    SecretYHmac = 3,
}
