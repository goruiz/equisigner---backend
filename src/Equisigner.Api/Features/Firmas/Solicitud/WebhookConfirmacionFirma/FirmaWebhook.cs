#nullable enable

using System.Security.Cryptography;
using System.Text;

namespace Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;

/// <summary>
/// Cabeceras y firma HMAC del webhook. Contrato compartido con el receptor:
/// <c>X-Webhook-Signature = "sha256=" + hex(HMACSHA256(secret, timestamp + "." + cuerpo))</c>,
/// con el timestamp en segundos Unix que viaja en <c>X-Webhook-Timestamp</c> y el cuerpo exacto enviado (UTF-8).
/// </summary>
public static class FirmaWebhook
{
    /// <summary>Id del evento: igual en todos los reintentos, sirve al receptor para no procesar dos veces.</summary>
    public const string CabeceraId = "X-Webhook-Id";

    /// <summary>Segundos Unix del momento del envío (parte de lo firmado).</summary>
    public const string CabeceraTimestamp = "X-Webhook-Timestamp";

    /// <summary>Firma HMAC-SHA256 del cuerpo.</summary>
    public const string CabeceraFirma = "X-Webhook-Signature";

    /// <summary>Secret en claro (autenticación Secret o SecretYHmac).</summary>
    public const string CabeceraSecret = "X-Webhook-Secret";

    /// <summary>Nombre del evento notificado.</summary>
    public const string CabeceraEvento = "X-Webhook-Event";

    public const string PrefijoFirma = "sha256=";

    /// <summary>Calcula <c>sha256=hex(HMACSHA256(secret, timestamp + "." + cuerpo))</c> en minúsculas.</summary>
    public static string Calcular(string secret, string timestamp, string cuerpo)
    {
        var clave = Encoding.UTF8.GetBytes(secret);
        var datos = Encoding.UTF8.GetBytes($"{timestamp}.{cuerpo}");
        return PrefijoFirma + Convert.ToHexStringLower(HMACSHA256.HashData(clave, datos));
    }

    /// <summary>Indica si el tipo de autenticación envía la firma HMAC.</summary>
    public static bool EnviaFirma(TipoAutenticacionWebhook tipo) =>
        tipo is TipoAutenticacionWebhook.Hmac or TipoAutenticacionWebhook.SecretYHmac;

    /// <summary>Indica si el tipo de autenticación envía el secret en claro.</summary>
    public static bool EnviaSecret(TipoAutenticacionWebhook tipo) =>
        tipo is TipoAutenticacionWebhook.Secret or TipoAutenticacionWebhook.SecretYHmac;
}
