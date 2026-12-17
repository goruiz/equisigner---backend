using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace Equisigner.Features.Firmas.Solicitud.Documento.DescargarDocumento.Infraestructura;

/// <inheritdoc cref="IGestorDocumentalDescargaClient" />
public class GestorDocumentalDescargaClient(IHttpClientFactory httpClientFactory) : IGestorDocumentalDescargaClient
{
    private static readonly JsonSerializerOptions OpcionesJson = new() { PropertyNameCaseInsensitive = true };

    private class DescargarDocumentoRespuestaDto
    {
        public string? Data { get; set; }
        public string? Message { get; set; }
        public int? Code { get; set; }
    }

    public async Task<string?> DescargarDocumentoAsync(string url, string token, string token2, string trama, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient();

        using var contenido = new StringContent(trama, Encoding.UTF8, "application/json");
        httpClient.DefaultRequestHeaders.Clear();
        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("apikey", token);
        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("sesa-key", token2);
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var respuesta = await httpClient.PostAsync(url, contenido, cancellationToken);
        if (!respuesta.IsSuccessStatusCode)
            return null;

        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);
        var resultado = JsonSerializer.Deserialize<DescargarDocumentoRespuestaDto>(cuerpo, OpcionesJson);

        return resultado?.Code == 200 ? resultado.Data : null;
    }

    public async Task<string?> DescargarDocumentoAlternoAsync(string url, string token, string trama, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient();

        using var contenido = new StringContent(trama, Encoding.UTF8, "text/xml");
        contenido.Headers.Clear();
        contenido.Headers.TryAddWithoutValidation("Content-Type", "text/xml; charset=utf-8");
        contenido.Headers.TryAddWithoutValidation("SOAPAction", token);

        using var respuesta = await httpClient.PostAsync(url, contenido, cancellationToken);
        if (!respuesta.IsSuccessStatusCode)
            return null;

        var cuerpoXml = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        var documento = XDocument.Parse(cuerpoXml);
        var resultado = documento.Descendants()
            .FirstOrDefault(e => e.Name.LocalName == "GetFileFianzasResult")?
            .Value;

        return string.IsNullOrWhiteSpace(resultado) ? null : resultado;
    }
}
