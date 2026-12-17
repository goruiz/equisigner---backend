using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Equisigner.Features.Firmas.Solicitud.Documento.SubirDocumentoGestorDocumental.Infraestructura;

/// <inheritdoc cref="IConsultaCrmClient" />
public class ConsultaCrmClient(IHttpClientFactory httpClientFactory) : IConsultaCrmClient
{
    private static readonly JsonSerializerOptions OpcionesJson = new() { PropertyNameCaseInsensitive = true };

    public async Task<FiniquitoDto?> ConsultarFiniquitoAsync(string url, string? token, string? token2, string codigo, CancellationToken cancellationToken = default)
    {
        var cuerpo = await EjecutarGetAsync($"{url}{codigo}", token, token2, cancellationToken);
        return string.IsNullOrWhiteSpace(cuerpo) ? null : JsonSerializer.Deserialize<FiniquitoDto>(cuerpo, OpcionesJson);
    }

    public async Task<DatosPolizaDto?> ConsultarPolizaAsync(string url, string? token, string? token2, string idpv, CancellationToken cancellationToken = default)
    {
        var cuerpo = await EjecutarGetAsync($"{url}{idpv}", token, token2, cancellationToken);
        return string.IsNullOrWhiteSpace(cuerpo) ? null : JsonSerializer.Deserialize<DatosPolizaDto>(cuerpo, OpcionesJson);
    }

    public async Task<DatosPolizaVidaDto?> ConsultarPolizaVidaAsync(string url, string? token, string? token2, string idpv, CancellationToken cancellationToken = default)
    {
        var body = $$"""
        {
            "nombre_procedimiento": "sp_detalle_poliza_x_idpv",
            "parametros": [
                {
                    "nombre": "id_pv",
                    "valor": "{{idpv}}",
                    "tipo_dato": "NUMERO"
                }
            ]
        }
        """;

        var httpClient = httpClientFactory.CreateClient();
        using var contenido = new StringContent(body, Encoding.UTF8, "application/json");
        httpClient.DefaultRequestHeaders.Clear();
        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("apikey", token);
        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("sesa-key", token2);
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var respuesta = await httpClient.PostAsync(url, contenido, cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        if (!respuesta.IsSuccessStatusCode || string.IsNullOrWhiteSpace(cuerpo))
            return null;

        var lista = JsonSerializer.Deserialize<List<DatosPolizaVidaDto>>(cuerpo, OpcionesJson);
        return lista is { Count: > 0 } ? lista[0] : null;
    }

    private async Task<string?> EjecutarGetAsync(string url, string? token, string? token2, CancellationToken cancellationToken)
    {
        var httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.Clear();
        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("apikey", token);
        httpClient.DefaultRequestHeaders.TryAddWithoutValidation("sesa-key", token2);
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var respuesta = await httpClient.GetAsync(url, cancellationToken);
        if (!respuesta.IsSuccessStatusCode)
            return null;

        return await respuesta.Content.ReadAsStringAsync(cancellationToken);
    }
}
