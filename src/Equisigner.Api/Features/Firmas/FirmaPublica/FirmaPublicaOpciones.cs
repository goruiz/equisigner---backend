namespace Equisigner.Features.Firmas.FirmaPublica;

/// <summary>Configuración de la página pública de firma (sección <c>Firma</c>).</summary>
public sealed class FirmaPublicaOpciones
{
    public const string Seccion = "Firma";

    /// <summary>
    /// URL base de la página pública de firma (por ejemplo <c>https://firma.ejemplo.com/firmar/</c>).
    /// Si está informada, el enlace de firma de las solicitudes individuales nuevas es
    /// <c>{UrlBasePaginaFirma}{id}</c> y sustituye a la <c>Url</c> de la credencial <c>EQUISIGNERFIRMASIMPLE</c>.
    /// Si está vacía se conserva el comportamiento original (URL de la credencial + id).
    /// </summary>
    public string UrlBasePaginaFirma { get; set; } = string.Empty;
}

/// <summary>Compone el enlace que recibe el firmante por correo.</summary>
public static class ConstructorUrlFirma
{
    /// <summary>
    /// Devuelve <c>{base}{id}</c>. La base es <paramref name="urlBaseConfigurada"/> si no está vacía y, en caso
    /// contrario, <paramref name="urlCredencial"/> (comportamiento heredado: concatenación directa, sin añadir separadores).
    /// La base configurada sí se normaliza para terminar en <c>/</c>.
    /// </summary>
    public static string Construir(string? urlCredencial, string? urlBaseConfigurada, Guid id)
    {
        if (string.IsNullOrWhiteSpace(urlBaseConfigurada))
            return (urlCredencial ?? string.Empty) + id;

        var baseUrl = urlBaseConfigurada.Trim();
        if (!baseUrl.EndsWith('/'))
            baseUrl += "/";
        return baseUrl + id;
    }
}
