#nullable enable

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;

// Nota (contrato abierto): pendiente de confirmar con Smart Insurance Hub cuando entregue el contrato final del webhook
// (nombres y campos del payload). Mientras tanto se usa el contrato del receptor de pruebas.

/// <summary>Cuerpo JSON que EquiSigner envía al webhook cuando la solicitud queda firmada.</summary>
/// <param name="IdEvento">Id del evento; el mismo que la cabecera <c>X-Webhook-Id</c>.</param>
/// <param name="TipoEvento">Por ahora siempre <see cref="TiposEventoWebhook.SolicitudFirmada"/>.</param>
/// <param name="FechaEvento">Momento en que se arma el aviso, hora de Ecuador.</param>
/// <param name="ReferenciaExterna">La que envió el sistema origen al crear la solicitud; se omite si no la envió.</param>
/// <param name="Solicitud">Datos de la solicitud firmada.</param>
public sealed record PayloadWebhookConfirmacionFirma(
    Guid IdEvento,
    string TipoEvento,
    DateTimeOffset FechaEvento,
    string? ReferenciaExterna,
    SolicitudPayloadWebhook Solicitud)
{
    private static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>JSON compacto que se envía y se firma tal cual.</summary>
    public string Serializar() => JsonSerializer.Serialize(this, OpcionesJson);
}

/// <param name="IdSolicitud">Id (Guid) de la solicitud devuelto al crearla (registro Guardado).</param>
/// <param name="Codigo">Código enviado al crear la solicitud.</param>
/// <param name="Entidad">Entidad de firma tal como se envía al crear (id legacy).</param>
/// <param name="Identificacion">Identificación del firmante.</param>
/// <param name="Email">Correo del firmante.</param>
/// <param name="Estado">Por ahora siempre <c>FIRMADO</c>.</param>
/// <param name="FechaFirma">Fecha del registro Firmado, hora de Ecuador.</param>
/// <param name="Documentos">Documentos firmados.</param>
public sealed record SolicitudPayloadWebhook(
    Guid IdSolicitud,
    string? Codigo,
    string? Entidad,
    string Identificacion,
    string Email,
    string Estado,
    DateTimeOffset FechaFirma,
    IReadOnlyList<DocumentoPayloadWebhook> Documentos);

/// <param name="IdDocumento">Id (Guid) del documento firmado.</param>
/// <param name="Nombre">Nombre del documento firmado, con extensión.</param>
public sealed record DocumentoPayloadWebhook(Guid IdDocumento, string Nombre);

/// <summary>Valores de <c>tipoEvento</c> y <c>estado</c> del payload.</summary>
public static class TiposEventoWebhook
{
    public const string SolicitudFirmada = "solicitud.firmada";
    public const string EstadoFirmado = "FIRMADO";
}
