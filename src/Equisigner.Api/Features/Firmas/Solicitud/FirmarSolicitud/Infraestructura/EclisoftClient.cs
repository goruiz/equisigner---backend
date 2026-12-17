using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;

/// <inheritdoc cref="IEclisoftClient" />
public class EclisoftClient(IHttpClientFactory httpClientFactory) : IEclisoftClient
{
    private static readonly JsonSerializerOptions OpcionesJson = new() { PropertyNameCaseInsensitive = true };

    public async Task<EclisoftResultadoDto<EclisoftAutenticacionDto>> AutenticarAsync(string url, string usuario, string contrasena, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Equisigner");
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var payload = new { username = usuario, password = contrasena };

        using var respuesta = await httpClient.PostAsJsonAsync(url, payload, OpcionesJson, cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        if (!respuesta.IsSuccessStatusCode)
            return new EclisoftResultadoDto<EclisoftAutenticacionDto> { Exitoso = false, Mensaje = cuerpo };

        var datos = JsonSerializer.Deserialize<EclisoftAutenticacionDto>(cuerpo, OpcionesJson);
        return new EclisoftResultadoDto<EclisoftAutenticacionDto> { Exitoso = true, Datos = datos };
    }

    public async Task<EclisoftResultadoDto<long?>> CrearSolicitudAsync(string url, string token, EclisoftClienteDto cliente, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Equisigner");
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var celular = cliente.Celular;
        var celularMovil = !string.IsNullOrEmpty(celular) && celular.Length > 1
            ? "+593" + celular[1..]
            : "+593";

        using var formulario = new MultipartFormDataContent
        {
            { new StringContent(cliente.Nombres ?? string.Empty), "given_name" },
            { new StringContent(cliente.ApellidoPaterno ?? string.Empty), "surname_1" },
            { new StringContent(cliente.ApellidoMaterno ?? string.Empty), "surname_2" },
            { new StringContent(cliente.Identificacion ?? string.Empty), "serial_number" },
            { new StringContent(cliente.Email ?? string.Empty), "email" },
            { new StringContent(celularMovil), "mobile_phone_number" },
            { new StringContent(cliente.Direccion ?? string.Empty), "residence_address" },
            { new StringContent(cliente.Ciudad ?? string.Empty), "residence_city" },
            { new StringContent(cliente.Provincia ?? string.Empty), "residence_province" },
            { new StringContent("EC"), "residence" }
        };

        using var respuesta = await httpClient.PostAsync(url, formulario, cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        if (!respuesta.IsSuccessStatusCode)
            return new EclisoftResultadoDto<long?> { Exitoso = false, Mensaje = cuerpo };

        using var documento = JsonDocument.Parse(cuerpo);
        var idSolicitud = documento.RootElement.TryGetProperty("detail", out var propiedad) && propiedad.TryGetInt64(out var valor)
            ? valor
            : (long?)null;

        return new EclisoftResultadoDto<long?> { Exitoso = true, Datos = idSolicitud };
    }

    public async Task<EclisoftResultadoDto<string>> SubirDocumentoAsync(string url, string signuuid, string token, string nombreArchivo, byte[] contenido, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Equisigner");
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var formulario = new MultipartFormDataContent();
        using var archivoContenido = new ByteArrayContent(contenido);
        formulario.Add(archivoContenido, "document", nombreArchivo);

        using var respuesta = await httpClient.PostAsync(url + signuuid, formulario, cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        if (!respuesta.IsSuccessStatusCode)
            return new EclisoftResultadoDto<string> { Exitoso = false, Mensaje = cuerpo };

        // Equivalente al legacy SubirDocumento.DResultado: { detail: [ { id, fileName } ], result, status }.
        // El id real de ECLISOFT para el documento subido viene en detail[0].id, no se genera localmente.
        using var documento = JsonDocument.Parse(cuerpo);
        var idDocumentoEclisoft = documento.RootElement.TryGetProperty("detail", out var detalle)
            && detalle.ValueKind == JsonValueKind.Array
            && detalle.GetArrayLength() > 0
            && detalle[0].TryGetProperty("id", out var propiedadId)
            ? propiedadId.GetString()
            : null;

        return new EclisoftResultadoDto<string> { Exitoso = true, Datos = idDocumentoEclisoft, Mensaje = cuerpo };
    }

    public async Task<EclisoftResultadoDto<string>> SubirImagenAsync(string url, string signuuid, string token, byte[] qrBytes, string nombreArchivo, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Equisigner");
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var formulario = new MultipartFormDataContent();
        using var archivoContenido = new ByteArrayContent(qrBytes);
        formulario.Add(archivoContenido, "image", nombreArchivo);

        using var respuesta = await httpClient.PostAsync(url + signuuid, formulario, cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        return new EclisoftResultadoDto<string> { Exitoso = respuesta.IsSuccessStatusCode, Datos = cuerpo, Mensaje = respuesta.IsSuccessStatusCode ? null : cuerpo };
    }

    public async Task<EclisoftResultadoDto<string>> GenerarOtpAsync(string url, string signuuid, string token, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Equisigner");
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var respuesta = await httpClient.PostAsync(url + signuuid, content: null, cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        return new EclisoftResultadoDto<string> { Exitoso = respuesta.IsSuccessStatusCode, Datos = cuerpo, Mensaje = respuesta.IsSuccessStatusCode ? null : cuerpo };
    }

    public async Task<EclisoftResultadoDto<string>> FirmarDocumentoAsync(string url, string signuuid, string token, string otp, List<EclisoftDocumentoFirmaDto> documentos, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Equisigner");
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var payload = new { otp, documentOptions = documentos };
        using var respuesta = await httpClient.PostAsJsonAsync(url + signuuid, payload, OpcionesJson, cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        return new EclisoftResultadoDto<string> { Exitoso = respuesta.IsSuccessStatusCode, Datos = cuerpo, Mensaje = respuesta.IsSuccessStatusCode ? null : cuerpo };
    }

    public async Task<List<string>> ConsultarDocumentoFirmadoAsync(string url, string signuuid, string token, List<string> idsDocumentos, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Equisigner");
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var documentosFirmados = new List<string>();

        foreach (var idDocumento in idsDocumentos)
        {
            var urlConsulta = $"{url}{signuuid}/signed/{idDocumento}";
            using var respuesta = await httpClient.GetAsync(urlConsulta, cancellationToken);

            if (!respuesta.IsSuccessStatusCode)
                throw new HttpRequestException($"ECLISOFT no devolvio el documento firmado '{idDocumento}' (HTTP {(int)respuesta.StatusCode}).", null, respuesta.StatusCode);

            // Equivalente al legacy SolicitudREST.GetAsync: el contenido devuelto es el
            // documento binario (PDF) firmado, no texto, por lo que debe leerse como bytes
            // y convertirse explicitamente a Base64 (no ReadAsStringAsync, que lo corrompe).
            var contenido = await respuesta.Content.ReadAsByteArrayAsync(cancellationToken);
            if (contenido.Length == 0)
                throw new InvalidOperationException($"ECLISOFT devolvio vacio el documento firmado '{idDocumento}'.");
            documentosFirmados.Add(Convert.ToBase64String(contenido));
        }

        return documentosFirmados;
    }

    public async Task<EclisoftResultadoDto<EclisoftOnboardingResultadoDto>> SubirDocumentoOnboardingAsync(string url, string token, string entidad, EclisoftOnboardingClienteDto cliente, byte[] contenido, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var formulario = new MultipartFormDataContent
        {
            { new StringContent(entidad), "entidad" },
            { new StringContent(JsonSerializer.Serialize(cliente, OpcionesJson), Encoding.UTF8, "application/json"), "cliente" }
        };
        using var archivoContenido = new ByteArrayContent(contenido);
        formulario.Add(archivoContenido, "file", "documento.pdf");

        using var respuesta = await httpClient.PostAsync(url, formulario, cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        if (!respuesta.IsSuccessStatusCode)
            return new EclisoftResultadoDto<EclisoftOnboardingResultadoDto> { Exitoso = false, Mensaje = cuerpo };

        var datos = JsonSerializer.Deserialize<EclisoftOnboardingResultadoDto>(cuerpo, OpcionesJson);
        return new EclisoftResultadoDto<EclisoftOnboardingResultadoDto> { Exitoso = true, Datos = datos };
    }
}
