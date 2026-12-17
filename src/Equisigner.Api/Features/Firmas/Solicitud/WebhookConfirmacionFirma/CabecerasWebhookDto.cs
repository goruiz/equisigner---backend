#nullable enable

namespace Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;

/// <summary>
/// Cabeceras HTTP adicionales para la llamada al webhook (por ejemplo, la API key de un gateway
/// delante del receptor). No se permiten las cabeceras que controla EquiSigner.
/// </summary>
public class CabecerasWebhookDto
{
    /// <summary>Valor de la API key del receptor. Opcional.</summary>
    public string? ApiKey { get; set; }

    /// <summary>
    /// Nombre de la cabecera en la que viaja <see cref="ApiKey"/>. Si se omite se usa
    /// <see cref="NombreCabeceraApiKeyPorDefecto"/>.
    /// </summary>
    public string? NombreCabeceraApiKey { get; set; }

    /// <summary>Otras cabeceras (nombre → valor) que se envían tal cual. Opcional.</summary>
    public Dictionary<string, string>? Adicionales { get; set; }

    /// <summary>Nombre de cabecera usado para la API key cuando no se indica otro.</summary>
    public const string NombreCabeceraApiKeyPorDefecto = "x-api-key";
}
