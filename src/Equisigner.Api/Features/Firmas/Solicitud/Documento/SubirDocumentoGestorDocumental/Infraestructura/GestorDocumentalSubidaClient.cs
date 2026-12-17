using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Equisigner.Features.Firmas.Solicitud.Documento.SubirDocumentoGestorDocumental.Infraestructura;

/// <inheritdoc cref="IGestorDocumentalSubidaClient" />
public class GestorDocumentalSubidaClient(IHttpClientFactory httpClientFactory) : IGestorDocumentalSubidaClient
{
    private static readonly JsonSerializerOptions OpcionesJson = new() { PropertyNameCaseInsensitive = true };

    private class SubirDocumentoRespuestaDto
    {
        [JsonPropertyName("message")]
        public string? Message { get; set; }

        [JsonPropertyName("code")]
        public int? Code { get; set; }
    }

    public async Task<(bool Exitoso, string? Mensaje)> SubirDocumentoAsync(string url, string token, string token2, string trama, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient();

        using var contenido = new StringContent(trama, Encoding.UTF8, "application/json");
        httpClient.DefaultRequestHeaders.Clear();
        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("apikey", token);
        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("sesa-key", token2);
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var respuesta = await httpClient.PostAsync(url, contenido, cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        if (!respuesta.IsSuccessStatusCode)
            return (false, cuerpo);

        var resultado = JsonSerializer.Deserialize<SubirDocumentoRespuestaDto>(cuerpo, OpcionesJson);

        // Equivalente al legacy GestorDocumental.cs::SubirDocumento: el exito se determina
        // unicamente por code == 200, sin exigir un texto exacto en message.
        var exitoso = resultado?.Code == 200;
        return (exitoso, resultado?.Message);
    }
}
