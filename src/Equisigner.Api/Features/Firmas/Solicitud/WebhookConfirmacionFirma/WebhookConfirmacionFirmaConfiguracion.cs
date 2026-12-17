#nullable enable

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;

/// <summary>
/// Configuración del webhook tal como se guarda en <c>WebhookEnvio.Configuracion</c> (fila "Registro"): JSON
/// legible (sin cifrar, por decisión del negocio) con el webhook completo tal como llegó, URL incluida
/// (la URL también queda en <c>Solicitud.WebhookUrl</c>, que es la que se usa al enviar). Se escribe al
/// crear la solicitud y se lee al firmar.
/// Se guarda solo lo que vino en el JSON de la petición, sin completar valores por defecto; los
/// valores que se usan cuando falta un dato se resuelven al enviar (<see cref="AutenticacionAEnviar"/>,
/// <see cref="NotificaEvento"/>).
/// </summary>
public sealed class WebhookConfirmacionFirmaConfiguracion
{
    private static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        // Deja tildes y símbolos tal cual en la BD (solo se guarda, nunca se inserta en HTML).
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>URL tal como llegó (normalizada), para que el JSON guardado tenga el webhook completo.</summary>
    public string? Url { get; set; }

    public TipoAutenticacionWebhook? Autenticacion { get; set; }

    public string? Secret { get; set; }

    public List<EventoWebhook>? Eventos { get; set; }

    public string? ReferenciaExterna { get; set; }

    public CabecerasWebhookDto? Cabeceras { get; set; }

    // Nota (contrato abierto): pendiente de confirmar con Smart Insurance Hub cuando entregue el contrato final del webhook
    // (cómo viaja el secret). Mientras tanto, si no se indica la autenticación se firma con HMAC.
    /// <summary>Autenticación que se aplica al enviar: la guardada o, si no se indicó, <see cref="TipoAutenticacionWebhook.Hmac"/>.</summary>
    [JsonIgnore]
    public TipoAutenticacionWebhook AutenticacionAEnviar => Autenticacion ?? TipoAutenticacionWebhook.Hmac;

    // Nota (contrato abierto): pendiente de confirmar con Smart Insurance Hub cuando entregue el contrato final del webhook
    // (qué eventos notificar). Mientras tanto, si no se indican eventos solo se avisa la firma.
    /// <summary>Indica si se notifica el evento: si no se indicaron eventos, solo <see cref="EventoWebhook.SolicitudFirmada"/>.</summary>
    public bool NotificaEvento(EventoWebhook evento) =>
        Eventos is { Count: > 0 } ? Eventos.Contains(evento) : evento == EventoWebhook.SolicitudFirmada;

    /// <summary>
    /// Construye la configuración a guardar a partir del DTO ya validado, copiando solo lo que vino
    /// (sin valores por defecto). Los textos vacíos se tratan como no enviados.
    /// </summary>
    public static WebhookConfirmacionFirmaConfiguracion DesdeDto(WebhookConfirmacionFirmaDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        return new WebhookConfirmacionFirmaConfiguracion
        {
            Url = NormalizarUrl(dto),
            Autenticacion = dto.Autenticacion,
            Secret = string.IsNullOrEmpty(dto.Secret) ? null : dto.Secret,
            Eventos = dto.Eventos is { Count: > 0 } ? [.. dto.Eventos] : null,
            ReferenciaExterna = string.IsNullOrWhiteSpace(dto.ReferenciaExterna) ? null : dto.ReferenciaExterna.Trim(),
            Cabeceras = NormalizarCabeceras(dto.Cabeceras),
        };
    }

    /// <summary>URL normalizada (sin espacios alrededor) para <c>Solicitud.WebhookUrl</c>.</summary>
    public static string NormalizarUrl(WebhookConfirmacionFirmaDto dto) => dto.Url.Trim();

    /// <summary>JSON compacto y legible para <c>WebhookEnvio.Configuracion</c>.</summary>
    public string Serializar() => JsonSerializer.Serialize(this, OpcionesJson);

    /// <summary>
    /// Lee la configuración guardada. Devuelve null si la columna está vacía. Lanza
    /// <see cref="JsonException"/> si el contenido no es un JSON válido (por ejemplo, si se editó a mano).
    /// </summary>
    public static WebhookConfirmacionFirmaConfiguracion? Deserializar(string? json) =>
        string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<WebhookConfirmacionFirmaConfiguracion>(json, OpcionesJson);

    private static CabecerasWebhookDto? NormalizarCabeceras(CabecerasWebhookDto? cabeceras)
    {
        if (cabeceras is null)
            return null;

        var tieneApiKey = !string.IsNullOrEmpty(cabeceras.ApiKey);
        var adicionales = cabeceras.Adicionales is { Count: > 0 } ? new Dictionary<string, string>(cabeceras.Adicionales) : null;
        if (!tieneApiKey && adicionales is null)
            return null;

        return new CabecerasWebhookDto
        {
            ApiKey = tieneApiKey ? cabeceras.ApiKey : null,
            NombreCabeceraApiKey = !tieneApiKey || string.IsNullOrWhiteSpace(cabeceras.NombreCabeceraApiKey)
                ? null
                : cabeceras.NombreCabeceraApiKey.Trim(),
            Adicionales = adicionales,
        };
    }
}
