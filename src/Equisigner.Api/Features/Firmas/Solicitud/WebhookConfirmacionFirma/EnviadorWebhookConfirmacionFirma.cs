#nullable enable

using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;

/// <summary>Envía el webhook de confirmación de firma (solo HTTP; no guarda nada en la BD).</summary>
public interface IEnviadorWebhookConfirmacionFirma
{
    /// <summary>
    /// Hace el POST con reintentos y devuelve el detalle de cada intento. Nunca lanza excepciones por
    /// fallas del receptor o de la red: el resultado indica si se entregó. Solo propaga la cancelación
    /// del token recibido.
    /// </summary>
    /// <param name="envio">Destino, configuración, id del evento y cuerpo a enviar.</param>
    /// <param name="cancelacion">Cancelación del envío.</param>
    /// <param name="alTerminarIntento">
    /// Opcional: se invoca al terminar cada intento, antes de esperar o reintentar, para que quien llama lo
    /// guarde de inmediato. Si lanza una excepción, el envío se corta y la excepción se propaga.
    /// </param>
    Task<ResultadoEnvioWebhook> EnviarAsync(
        EnvioWebhook envio,
        CancellationToken cancelacion = default,
        Func<IntentoEnvioWebhook, Task>? alTerminarIntento = null);
}

/// <summary>
/// Implementación con <c>IHttpClientFactory</c> (cliente <see cref="ConexionWebhookSegura.NombreCliente"/>):
/// POST JSON con <c>X-Webhook-Id</c>, <c>X-Webhook-Timestamp</c>, <c>X-Webhook-Event</c>, firma HMAC y/o
/// secret según la autenticación configurada, ApiKey y cabeceras adicionales. Reintenta con espera
/// exponencial ante timeout, error de red, 408, 429 y 5xx; no reintenta otros 4xx, 3xx, ni destinos no
/// permitidos. La firma se recalcula en cada intento con su propio timestamp.
/// </summary>
public sealed class EnviadorWebhookConfirmacionFirma(
    IHttpClientFactory fabricaHttp,
    IOptions<WebhookConfirmacionFirmaOpciones> opcionesConfiguradas,
    ILogger<EnviadorWebhookConfirmacionFirma> logger) : IEnviadorWebhookConfirmacionFirma
{
    private const string AgenteUsuario = "EquiSigner-Webhook/1.0";
    private const string TipoContenido = "application/json; charset=utf-8";
    private readonly WebhookConfirmacionFirmaOpciones opciones = opcionesConfiguradas.Value;

    public async Task<ResultadoEnvioWebhook> EnviarAsync(
        EnvioWebhook envio,
        CancellationToken cancelacion = default,
        Func<IntentoEnvioWebhook, Task>? alTerminarIntento = null)
    {
        ArgumentNullException.ThrowIfNull(envio);
        var intentos = new List<IntentoEnvioWebhook>();

        var errorConfiguracion = ValidarConfiguracion(envio, out var uri);
        if (errorConfiguracion is not null)
        {
            var intentoInvalido = new IntentoEnvioWebhook(1, FechaEcuador.Ahora, 0, null, false, errorConfiguracion, null, new Dictionary<string, string>());
            intentos.Add(intentoInvalido);
            logger.LogWarning("Webhook {IdEvento} no enviado: {Error}", envio.IdEvento, errorConfiguracion);
            if (alTerminarIntento is not null)
                await alTerminarIntento(intentoInvalido);
            return new ResultadoEnvioWebhook(false, intentos);
        }

        var cliente = fabricaHttp.CreateClient(ConexionWebhookSegura.NombreCliente);
        var maxIntentos = opciones.MaxIntentosEfectivo;

        for (var numero = 1; numero <= maxIntentos; numero++)
        {
            var (intento, reintentar) = await EjecutarIntentoAsync(cliente, uri!, envio, numero, cancelacion);
            intentos.Add(intento);

            // Se entrega el intento apenas termina, para que quede guardado aunque el proceso se caiga después.
            if (alTerminarIntento is not null)
                await alTerminarIntento(intento);

            if (intento.Exitoso)
            {
                logger.LogInformation("Webhook {IdEvento} entregado a {Host} en el intento {Intento} (HTTP {Codigo}, {DuracionMs} ms).",
                    envio.IdEvento, uri!.Host, numero, intento.CodigoHttp, intento.DuracionMs);
                return new ResultadoEnvioWebhook(true, intentos);
            }

            logger.LogWarning("Webhook {IdEvento} hacia {Host} falló en el intento {Intento}/{Max}: {Error}",
                envio.IdEvento, uri!.Host, numero, maxIntentos, intento.Error);

            if (!reintentar)
                break;

            if (numero < maxIntentos)
                await Task.Delay(opciones.EsperaTrasIntento(numero), cancelacion);
        }

        return new ResultadoEnvioWebhook(false, intentos);
    }

    private async Task<(IntentoEnvioWebhook Intento, bool Reintentar)> EjecutarIntentoAsync(
        HttpClient cliente, Uri uri, EnvioWebhook envio, int numero, CancellationToken cancelacion)
    {
        var fecha = FechaEcuador.Ahora;
        var cabeceras = ConstruirCabeceras(envio);
        using var mensaje = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = new StringContent(envio.Cuerpo, Encoding.UTF8, "application/json"),
        };
        foreach (var (nombre, valor) in cabeceras)
            mensaje.Headers.TryAddWithoutValidation(nombre, valor);

        var cabecerasRegistradas = new Dictionary<string, string>(cabeceras, StringComparer.OrdinalIgnoreCase)
        {
            ["Content-Type"] = TipoContenido,
        };

        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancelacion);
        limite.CancelAfter(opciones.TimeoutEfectivo);
        var cronometro = Stopwatch.StartNew();

        try
        {
            using var respuesta = await cliente.SendAsync(mensaje, HttpCompletionOption.ResponseHeadersRead, limite.Token);
            var cuerpoRespuesta = await LeerRespuestaAsync(respuesta, limite.Token);
            var codigo = (int)respuesta.StatusCode;
            var duracion = (int)cronometro.ElapsedMilliseconds;

            if (respuesta.IsSuccessStatusCode)
                return (new IntentoEnvioWebhook(numero, fecha, duracion, codigo, true, null, cuerpoRespuesta, cabecerasRegistradas), false);

            var error = codigo is >= 300 and < 400
                ? $"HTTP {codigo}: el receptor respondió con una redirección{(respuesta.Headers.Location is null ? "" : $" a {respuesta.Headers.Location}")}; no se siguen redirecciones"
                : $"HTTP {codigo}";
            return (new IntentoEnvioWebhook(numero, fecha, duracion, codigo, false, error, cuerpoRespuesta, cabecerasRegistradas), EsReintentable(respuesta.StatusCode));
        }
        catch (OperationCanceledException) when (!cancelacion.IsCancellationRequested)
        {
            return (Fallo($"Timeout de {opciones.TimeoutEfectivo.TotalSeconds:0} s sin respuesta del receptor"), true);
        }
        catch (HttpRequestException ex) when (BuscarInterna<DestinoWebhookNoPermitidoException>(ex) is { } bloqueo)
        {
            return (Fallo(bloqueo.Message), false);
        }
        catch (HttpRequestException ex)
        {
            return (Fallo($"Error de conexión: {DescribirError(ex)}"), true);
        }

        IntentoEnvioWebhook Fallo(string error) =>
            new(numero, fecha, (int)cronometro.ElapsedMilliseconds, null, false, error, null, cabecerasRegistradas);
    }

    private static string? ValidarConfiguracion(EnvioWebhook envio, out Uri? uri)
    {
        uri = null;
        if (!WebhookConfirmacionFirmaValidador.IntentarObtenerUri(envio.Url, out uri))
            return $"Configuración inválida: la URL '{envio.Url}' no es una URL absoluta http o https.";

        return null;
    }

    private static Dictionary<string, string> ConstruirCabeceras(EnvioWebhook envio)
    {
        var configuracion = envio.Configuracion;
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var cabeceras = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["User-Agent"] = AgenteUsuario,
            [FirmaWebhook.CabeceraId] = envio.IdEvento.ToString(),
            [FirmaWebhook.CabeceraEvento] = envio.Evento.ToString(),
            [FirmaWebhook.CabeceraTimestamp] = timestamp,
        };

        // Solo la Url es obligatoria: la firma y el secret se envían únicamente si vino Secret.
        var tieneSecret = !string.IsNullOrEmpty(configuracion.Secret);
        if (tieneSecret && FirmaWebhook.EnviaFirma(configuracion.AutenticacionAEnviar))
            cabeceras[FirmaWebhook.CabeceraFirma] = FirmaWebhook.Calcular(configuracion.Secret!, timestamp, envio.Cuerpo);

        if (tieneSecret && FirmaWebhook.EnviaSecret(configuracion.AutenticacionAEnviar))
            cabeceras[FirmaWebhook.CabeceraSecret] = configuracion.Secret!;

        if (configuracion.Cabeceras is { } extra)
        {
            // Las reservadas ya se rechazan al crear; aquí se ignoran por si el JSON se editó a mano.
            foreach (var (nombre, valor) in extra.Adicionales ?? [])
                if (!cabeceras.ContainsKey(nombre))
                    cabeceras[nombre] = valor;

            // Nota (contrato abierto): pendiente de confirmar con Smart Insurance Hub cuando entregue el contrato final del webhook
            // (nombre de la cabecera de la ApiKey). Mientras tanto, si no se indica se usa x-api-key.
            if (!string.IsNullOrEmpty(extra.ApiKey))
                cabeceras[string.IsNullOrWhiteSpace(extra.NombreCabeceraApiKey) ? CabecerasWebhookDto.NombreCabeceraApiKeyPorDefecto : extra.NombreCabeceraApiKey] = extra.ApiKey;
        }

        return cabeceras;
    }

    private static async Task<string?> LeerRespuestaAsync(HttpResponseMessage respuesta, CancellationToken cancelacion)
    {
        await using var flujo = await respuesta.Content.ReadAsStreamAsync(cancelacion);
        using var lector = new StreamReader(flujo, Encoding.UTF8);
        var bufer = new char[WebhookEnvioEntidad.LongitudMaximaRespuesta];
        var leidos = 0;
        int n;
        while (leidos < bufer.Length && (n = await lector.ReadAsync(bufer.AsMemory(leidos), cancelacion)) > 0)
            leidos += n;
        return leidos == 0 ? null : new string(bufer, 0, leidos);
    }

    private static bool EsReintentable(HttpStatusCode codigo) =>
        codigo is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests || (int)codigo >= 500;

    private static T? BuscarInterna<T>(Exception ex) where T : Exception
    {
        for (Exception? actual = ex; actual is not null; actual = actual.InnerException)
            if (actual is T encontrada)
                return encontrada;
        return null;
    }

    private static string DescribirError(Exception ex)
    {
        var mensajes = new List<string>();
        for (Exception? actual = ex; actual is not null; actual = actual.InnerException)
            if (!mensajes.Contains(actual.Message))
                mensajes.Add(actual.Message);
        var texto = string.Join(" | ", mensajes);
        return texto.Length <= WebhookEnvioEntidad.LongitudMaximaError - 50 ? texto : texto[..(WebhookEnvioEntidad.LongitudMaximaError - 50)];
    }
}
