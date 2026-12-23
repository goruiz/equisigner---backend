using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;

/// <inheritdoc cref="IEclisoftClient" />
public class EclisoftClient(IHttpClientFactory httpClientFactory) : IEclisoftClient
{
    private static readonly JsonSerializerOptions OpcionesJson = new() { PropertyNameCaseInsensitive = true };

    /// <summary>
    /// Ejecuta una llamada HTTP a ECLISOFT. Si no hay conexión, la URL no es válida o se agota el tiempo, lanza
    /// <see cref="EclisoftNoDisponibleException"/> indicando el paso y la URL, en lugar de una excepción de red cruda.
    /// </summary>
    private static async Task<HttpResponseMessage> LlamarAsync(int paso, string nombrePaso, string metodo, string url, Func<Task<HttpResponseMessage>> envio, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out _))
            throw NoDisponible(paso, nombrePaso, metodo, url, "la URL de la credencial no es una dirección absoluta válida", null);

        try
        {
            return await envio();
        }
        catch (HttpRequestException ex)
        {
            throw NoDisponible(paso, nombrePaso, metodo, url, $"no se pudo conectar: {(ex.InnerException ?? ex).Message}", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw NoDisponible(paso, nombrePaso, metodo, url, "Eclisoft no respondió dentro del tiempo límite", ex);
        }
    }

    private static EclisoftNoDisponibleException NoDisponible(int paso, string nombrePaso, string metodo, string url, string motivo, Exception? causa)
    {
        var detalle = $"Eclisoft, paso {paso} ({nombrePaso}): {motivo.TrimEnd('.', ' ')}. Llamada: {metodo} {url}";
        TrazaFirma.Nota($"SIN RESPUESTA DE ECLISOFT - {detalle}");
        return new EclisoftNoDisponibleException(detalle, causa);
    }

    private static string Rechazo(HttpResponseMessage respuesta, string cuerpo) =>
        $"HTTP {(int)respuesta.StatusCode} {respuesta.ReasonPhrase}: {cuerpo}".TrimEnd();

    public async Task<EclisoftResultadoDto<EclisoftAutenticacionDto>> AutenticarAsync(string url, string usuario, string contrasena, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Equisigner");
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var payload = new { username = usuario, password = contrasena };

        TrazaFirma.Paso(1, "AUTENTICAR en Eclisoft", "pedir un token (id_token) para poder llamar a las demás APIs", "POST", url,
            "JSON:",
            $"  username = {usuario}",
            "  password = ******** (no se imprime)");

        using var respuesta = await LlamarAsync(1, "autenticar", "POST", url, () => httpClient.PostAsJsonAsync(url, payload, OpcionesJson, cancellationToken), cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        if (!respuesta.IsSuccessStatusCode)
        {
            TrazaFirma.Respuesta((int)respuesta.StatusCode, cuerpo, "Eclisoft rechazó la autenticación (revise usuario y contraseña de la credencial): la firma se aborta");
            return new EclisoftResultadoDto<EclisoftAutenticacionDto> { Exitoso = false, Mensaje = Rechazo(respuesta, cuerpo) };
        }

        var datos = JsonSerializer.Deserialize<EclisoftAutenticacionDto>(cuerpo, OpcionesJson);
        TrazaFirma.Respuesta((int)respuesta.StatusCode, cuerpo,
            $"se guarda el token {TrazaFirma.Token(datos?.IdToken)} y se usará como 'Bearer' en los pasos 2 a 7. "
            + "El 'otp' de esta respuesta se reemplaza luego por el de la credencial de BD (columna Otp)");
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

        TrazaFirma.Paso(2, "CREAR SOLICITUD de firma en Eclisoft", "registrar al firmante; Eclisoft devuelve el 'signuuid' que identifica esta firma", "POST", url,
            "Formulario multipart:",
            $"  given_name = {cliente.Nombres}",
            $"  surname_1 = {cliente.ApellidoPaterno}",
            $"  surname_2 = {cliente.ApellidoMaterno}",
            $"  serial_number = {cliente.Identificacion}   (cédula)",
            $"  email = {cliente.Email}",
            $"  mobile_phone_number = {celularMovil}   (celular local {celular} con prefijo +593)",
            $"  residence_address = {cliente.Direccion}",
            $"  residence_city = {cliente.Ciudad}",
            $"  residence_province = {cliente.Provincia}",
            "  residence = EC");

        using var respuesta = await LlamarAsync(2, "crear solicitud", "POST", url, () => httpClient.PostAsync(url, formulario, cancellationToken), cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        if (!respuesta.IsSuccessStatusCode)
        {
            TrazaFirma.Respuesta((int)respuesta.StatusCode, cuerpo, "Eclisoft no creó la solicitud (suele ser por datos del firmante inválidos: cédula, correo o celular): la firma se aborta");
            return new EclisoftResultadoDto<long?> { Exitoso = false, Mensaje = Rechazo(respuesta, cuerpo) };
        }

        using var documento = JsonDocument.Parse(cuerpo);
        var idSolicitud = documento.RootElement.TryGetProperty("detail", out var propiedad) && propiedad.TryGetInt64(out var valor)
            ? valor
            : (long?)null;
        TrazaFirma.Respuesta((int)respuesta.StatusCode, cuerpo,
            idSolicitud is > 0
                ? $"'detail' es el signuuid = {idSolicitud}; se agrega al final de las URLs de los pasos 3 a 7"
                : "NO vino un signuuid numérico en 'detail': la firma se aborta");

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

        TrazaFirma.Paso(3, "SUBIR DOCUMENTO (PDF original)", "entregar a Eclisoft el PDF que se va a firmar", "POST", url + signuuid,
            "Formulario multipart:",
            $"  document = archivo '{nombreArchivo}' ({TrazaFirma.Tamano(contenido.Length)})");

        using var respuesta = await LlamarAsync(3, "subir documento", "POST", url + signuuid, () => httpClient.PostAsync(url + signuuid, formulario, cancellationToken), cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        if (!respuesta.IsSuccessStatusCode)
        {
            TrazaFirma.Respuesta((int)respuesta.StatusCode, cuerpo, "Eclisoft rechazó el documento: la firma se aborta");
            return new EclisoftResultadoDto<string> { Exitoso = false, Mensaje = Rechazo(respuesta, cuerpo) };
        }

        // Respuesta de ECLISOFT: { detail: [ { id, fileName } ], result, status }.
        // El id real de ECLISOFT para el documento subido viene en detail[0].id, no se genera localmente.
        using var documento = JsonDocument.Parse(cuerpo);
        var idDocumentoEclisoft = documento.RootElement.TryGetProperty("detail", out var detalle)
            && detalle.ValueKind == JsonValueKind.Array
            && detalle.GetArrayLength() > 0
            && detalle[0].TryGetProperty("id", out var propiedadId)
            ? propiedadId.GetString()
            : null;
        TrazaFirma.Respuesta((int)respuesta.StatusCode, cuerpo,
            $"'detail[0].id' = {idDocumentoEclisoft ?? "(no vino)"} es el id del documento EN ECLISOFT; es el que se usará en el paso 6 para firmar y en el 7 para descargar");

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

        TrazaFirma.Paso(4, "SUBIR IMAGEN (código QR)", "Eclisoft estampa este QR junto a la firma en el PDF", "POST", url + signuuid,
            "Formulario multipart:",
            $"  image = archivo '{nombreArchivo}' ({TrazaFirma.Tamano(qrBytes.Length)}), QR con identificación, nombre, correo y fecha");

        using var respuesta = await LlamarAsync(4, "subir imagen QR", "POST", url + signuuid, () => httpClient.PostAsync(url + signuuid, formulario, cancellationToken), cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        TrazaFirma.Respuesta((int)respuesta.StatusCode, cuerpo,
            respuesta.IsSuccessStatusCode ? "QR aceptado (solo se verifica el HTTP 200)" : "Eclisoft rechazó la imagen: la firma se aborta");

        return new EclisoftResultadoDto<string> { Exitoso = respuesta.IsSuccessStatusCode, Datos = cuerpo, Mensaje = respuesta.IsSuccessStatusCode ? null : Rechazo(respuesta, cuerpo) };
    }

    public async Task<EclisoftResultadoDto<string>> GenerarOtpAsync(string url, string signuuid, string token, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Equisigner");
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        TrazaFirma.Paso(5, "GENERAR OTP", "pedir a Eclisoft que genere el código OTP de esta firma (se envía al firmante)", "POST", url + signuuid);

        using var respuesta = await LlamarAsync(5, "generar OTP", "POST", url + signuuid, () => httpClient.PostAsync(url + signuuid, content: null, cancellationToken), cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        TrazaFirma.Respuesta((int)respuesta.StatusCode, cuerpo,
            respuesta.IsSuccessStatusCode ? "OTP generado en Eclisoft (solo se verifica el HTTP 200; el código no viene en la respuesta)" : "Eclisoft no generó el OTP: la firma se aborta");

        return new EclisoftResultadoDto<string> { Exitoso = respuesta.IsSuccessStatusCode, Datos = cuerpo, Mensaje = respuesta.IsSuccessStatusCode ? null : Rechazo(respuesta, cuerpo) };
    }

    public async Task<EclisoftResultadoDto<string>> FirmarDocumentoAsync(string url, string signuuid, string token, string otp, List<EclisoftDocumentoFirmaDto> documentos, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient();
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Equisigner");
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var payload = new { otp, documentOptions = documentos };

        var envia = new List<string> { "JSON:", $"  otp = {otp}   (el OTP de la credencial de BD, no el que digitó el cliente)", "  documentOptions:" };
        envia.AddRange(documentos.Select(d => $"    - id = {d.Id}, position = '{d.Posicion}', page = '{d.Pagina}'"));
        TrazaFirma.Paso(6, "FIRMAR", "ejecutar la firma: Eclisoft firma cada documento en la posición indicada", "POST", url + signuuid, [.. envia]);

        using var respuesta = await LlamarAsync(6, "firmar", "POST", url + signuuid, () => httpClient.PostAsJsonAsync(url + signuuid, payload, OpcionesJson, cancellationToken), cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        TrazaFirma.Respuesta((int)respuesta.StatusCode, cuerpo,
            respuesta.IsSuccessStatusCode ? "Eclisoft aceptó la firma (solo se verifica el HTTP 200)" : "Eclisoft rechazó la firma (revise el OTP enviado y la posición de firma): no se guarda nada como firmado");

        return new EclisoftResultadoDto<string> { Exitoso = respuesta.IsSuccessStatusCode, Datos = cuerpo, Mensaje = respuesta.IsSuccessStatusCode ? null : Rechazo(respuesta, cuerpo) };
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
            TrazaFirma.Paso(7, "CONSULTAR DOCUMENTO FIRMADO", "descargar el PDF ya firmado", "GET", urlConsulta);
            using var respuesta = await LlamarAsync(7, "consultar documento firmado", "GET", urlConsulta, () => httpClient.GetAsync(urlConsulta, cancellationToken), cancellationToken);

            if (!respuesta.IsSuccessStatusCode)
            {
                TrazaFirma.Respuesta((int)respuesta.StatusCode, await respuesta.Content.ReadAsStringAsync(cancellationToken), "Eclisoft no entregó el PDF firmado: se lanza error");
                throw new HttpRequestException($"ECLISOFT firmó el documento pero no lo devolvió (paso 7, documento '{idDocumento}', signuuid {signuuid}, HTTP {(int)respuesta.StatusCode}); requiere conciliación manual.", null, respuesta.StatusCode);
            }

            // El contenido devuelto es el
            // documento binario (PDF) firmado, no texto, por lo que debe leerse como bytes
            // y convertirse explicitamente a Base64 (no ReadAsStringAsync, que lo corrompe).
            var contenido = await respuesta.Content.ReadAsByteArrayAsync(cancellationToken);
            TrazaFirma.Respuesta((int)respuesta.StatusCode,
                $"(PDF binario, {TrazaFirma.Tamano(contenido.Length)}, {(contenido.AsSpan().StartsWith("%PDF"u8) ? "empieza con %PDF: es un PDF válido" : "NO empieza con %PDF")})",
                contenido.Length == 0 ? "PDF vacío: se lanza error" : "se convierte a Base64 y se guarda como documento firmado");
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

        using var respuesta = await LlamarAsync(1, "firma acreditada (onboarding)", "POST", url, () => httpClient.PostAsync(url, formulario, cancellationToken), cancellationToken);
        var cuerpo = await respuesta.Content.ReadAsStringAsync(cancellationToken);

        if (!respuesta.IsSuccessStatusCode)
            return new EclisoftResultadoDto<EclisoftOnboardingResultadoDto> { Exitoso = false, Mensaje = Rechazo(respuesta, cuerpo) };

        var datos = JsonSerializer.Deserialize<EclisoftOnboardingResultadoDto>(cuerpo, OpcionesJson);
        return new EclisoftResultadoDto<EclisoftOnboardingResultadoDto> { Exitoso = true, Datos = datos };
    }
}
