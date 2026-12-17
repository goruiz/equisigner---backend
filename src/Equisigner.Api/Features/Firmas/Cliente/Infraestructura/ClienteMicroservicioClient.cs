using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Equisigner.Features.Firmas.Cliente.Infraestructura;

/// <inheritdoc cref="IClienteMicroservicioClient"/>
public class ClienteMicroservicioClient(IHttpClientFactory httpClientFactory) : IClienteMicroservicioClient
{
    public async Task<ClienteMicroservicioRespuestaDto?> ConsultarAsync(string url, string token, string identificacion)
    {
        // Equivalente
        // (SolicitudREST.Post): el microservicio requiere un POST con estos parametros exactos,
        // no un GET simple por identificacion.
        var parametros = new
        {
            sCodUsuario = "admin",
            sValorParametro = identificacion,
            iTipoParametro = "0",
            bConsultarEstado = false,
            bConsultarLA = false,
            bEmviarEmailLA = false
        };

        // Se usa una peticion propia (headers por solicitud) en lugar de IHttpService, cuyo
        // HttpClient compartido limpia DefaultRequestHeaders en cada llamada y no es seguro con
        // el procesamiento masivo en paralelo. Se replican los headers del legacy
        // (SolicitudREST.Post): Accept JSON y User-Agent "Equisigner".
        using var peticion = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(parametros)
        };
        if (!string.IsNullOrEmpty(token))
            peticion.Headers.TryAddWithoutValidation("Authorization", $"Bearer {token}");
        peticion.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        peticion.Headers.UserAgent.ParseAdd("Equisigner");

        var cliente = httpClientFactory.CreateClient();
        using var respuestaHttp = await cliente.SendAsync(peticion);
        var cuerpo = await respuestaHttp.Content.ReadAsStringAsync();

        ClienteMicroservicioRespuestaDto? respuesta;
        try
        {
            respuesta = JsonSerializer.Deserialize<ClienteMicroservicioRespuestaDto>(cuerpo,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (JsonException)
        {
            var resumen = cuerpo.Length > 200 ? cuerpo[..200] : cuerpo;
            throw new InvalidOperationException(
                $"El microservicio de clientes respondio HTTP {(int)respuestaHttp.StatusCode} con un contenido que no es JSON: {resumen}");
        }

        if (respuesta?.codigo == "500")
            return null;

        return respuesta;
    }
}
