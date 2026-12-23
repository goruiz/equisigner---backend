using System.Net.Http.Json;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;

namespace Equisigner.Features.Firmas.Diagnostico;

/// <summary>Estado de una credencial de ECLISOFT en el catálogo (nunca incluye la contraseña).</summary>
public sealed record DiagnosticoCredencialDto(
    string Identificador, string Paso, string? Url, string? Usuario, bool TieneContrasena, bool TieneOtp,
    List<string> Problemas, string? Conexion);

/// <summary>Resultado de autenticarse de verdad contra ECLISOFT (solo el paso 1; no crea solicitudes ni envía OTP).</summary>
public sealed record DiagnosticoAutenticacionDto(string Identificador, bool Exitoso, string Resultado);

/// <summary>Resultado del diagnóstico de ECLISOFT.</summary>
public sealed record DiagnosticoEclisoftRespuestaDto(
    bool Listo, string Destino, List<string> Resumen, List<DiagnosticoCredencialDto> Credenciales,
    List<DiagnosticoAutenticacionDto>? PruebaAutenticacion);

/// <summary>
/// Revisa si el catálogo de credenciales deja la firma lista para ejecutarse. Sin <c>probar</c> solo lee la base de datos;
/// con <c>probar</c> además comprueba que cada URL responda y que el usuario/contraseña autentique (paso 1).
/// </summary>
public sealed class DiagnosticoEclisoftManejador(ICatalogoCredencialesQueryService catalogoCredenciales, IHttpClientFactory httpClientFactory)
{
    private static readonly TimeSpan TiempoLimite = TimeSpan.FromSeconds(10);

    public async Task<DiagnosticoEclisoftRespuestaDto> EjecutarAsync(bool probar, CancellationToken cancellationToken = default)
    {
        var credenciales = new Dictionary<string, CatalogoCredencialEntidad?>();
        foreach (var requerida in ReglasEclisoft.Todas)
            credenciales[requerida.Identificador] = await catalogoCredenciales.BuscarPorIdentificadorAsync(requerida.Identificador, cancellationToken);

        var hallazgos = ReglasEclisoft.Validar(ReglasEclisoft.Todas, credenciales);
        var conexiones = new Dictionary<string, string>();
        var autenticaciones = probar ? new List<DiagnosticoAutenticacionDto>() : null;

        if (probar)
        {
            var cacheUrl = new Dictionary<string, string>();
            foreach (var requerida in ReglasEclisoft.Todas)
            {
                var credencial = credenciales[requerida.Identificador];
                if (credencial is null || !Uri.TryCreate(credencial.Url?.Trim(), UriKind.Absolute, out var uri))
                    continue;

                var url = uri.ToString();
                if (!cacheUrl.TryGetValue(url, out var estado))
                    cacheUrl[url] = estado = await ProbarAlcanceAsync(url, cancellationToken);
                conexiones[requerida.Identificador] = estado;
                if (estado.StartsWith("SIN CONEXION", StringComparison.Ordinal))
                    hallazgos.Add(new(requerida.Identificador, true, $"No se pudo alcanzar {url}: {estado}"));

                if (requerida.EsAutenticacion && !string.IsNullOrWhiteSpace(credencial.Usuario) && !string.IsNullOrWhiteSpace(credencial.Contrasena)
                    && !estado.StartsWith("SIN CONEXION", StringComparison.Ordinal))
                {
                    var prueba = await ProbarAutenticacionAsync(requerida.Identificador, url, credencial.Usuario!, credencial.Contrasena!, cancellationToken);
                    autenticaciones!.Add(prueba);
                    if (!prueba.Exitoso)
                        hallazgos.Add(new(requerida.Identificador, true, $"La autenticación falló: {prueba.Resultado}"));
                }
            }
        }

        var detalle = ReglasEclisoft.Todas.Select(r =>
        {
            var c = credenciales[r.Identificador];
            conexiones.TryGetValue(r.Identificador, out var conexion);
            return new DiagnosticoCredencialDto(
                r.Identificador, r.Paso, c?.Url, c?.Usuario, !string.IsNullOrWhiteSpace(c?.Contrasena), !string.IsNullOrWhiteSpace(c?.Otp),
                hallazgos.Where(h => h.Identificador == r.Identificador).Select(h => (h.EsError ? "ERROR: " : "AVISO: ") + h.Mensaje).ToList(),
                conexion);
        }).ToList();

        var resumen = hallazgos
            .OrderByDescending(h => h.EsError)
            .Select(h => $"{(h.EsError ? "ERROR" : "AVISO")} [{h.Identificador}] {h.Mensaje}")
            .ToList();
        var listo = hallazgos.All(h => !h.EsError);
        if (listo)
            resumen.Insert(0, probar ? "OK: credenciales completas, URLs alcanzables y autenticación correcta." : "OK: las 8 credenciales están completas (use ?probar=true para comprobar conexión y autenticación).");

        return new DiagnosticoEclisoftRespuestaDto(listo, Destino(credenciales), resumen, detalle, autenticaciones);
    }

    /// <summary>Texto que dice a dónde apunta la firma: simulador local, un Eclisoft real o una mezcla (que falla).</summary>
    public static string Destino(IReadOnlyDictionary<string, CatalogoCredencialEntidad?> credenciales)
    {
        var hosts = ReglasEclisoft.Todas
            .Select(r => ReglasEclisoft.Host(credenciales.GetValueOrDefault(r.Identificador)?.Url))
            .Where(h => h is not null)
            .Distinct()
            .ToList();
        if (hosts.Count == 0)
            return "sin destino (no hay URLs configuradas)";
        if (hosts.All(ReglasEclisoft.EsLocal))
            return $"SIMULADOR LOCAL ({string.Join(", ", hosts)})";
        if (hosts.Any(ReglasEclisoft.EsLocal))
            return $"MEZCLA de simulador y Eclisoft real ({string.Join(", ", hosts)})";
        return $"ECLISOFT REAL ({string.Join(", ", hosts)})";
    }

    /// <summary>Cliente con las mismas cabeceras que usa <see cref="EclisoftClient"/> (algunos WAF rechazan peticiones sin User-Agent).</summary>
    private HttpClient CrearCliente()
    {
        var cliente = httpClientFactory.CreateClient();
        cliente.DefaultRequestHeaders.UserAgent.ParseAdd("Equisigner");
        cliente.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
        return cliente;
    }

    private async Task<string> ProbarAlcanceAsync(string url, CancellationToken cancellationToken)
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TiempoLimite);
        try
        {
            // Cualquier respuesta HTTP (incluso 401/404/405) prueba que el servidor está alcanzable; solo es un GET.
            using var respuesta = await CrearCliente().GetAsync(url, limite.Token);
            return $"alcanzable (HTTP {(int)respuesta.StatusCode})";
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return $"SIN CONEXION: sin respuesta en {TiempoLimite.TotalSeconds:0} s";
        }
        catch (HttpRequestException ex)
        {
            return $"SIN CONEXION: {(ex.InnerException ?? ex).Message}";
        }
    }

    private async Task<DiagnosticoAutenticacionDto> ProbarAutenticacionAsync(string identificador, string url, string usuario, string contrasena, CancellationToken cancellationToken)
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(TiempoLimite);
        try
        {
            using var respuesta = await CrearCliente().PostAsJsonAsync(url, new { username = usuario, password = contrasena }, limite.Token);
            var cuerpo = await respuesta.Content.ReadAsStringAsync(limite.Token);
            if (!respuesta.IsSuccessStatusCode)
                return new(identificador, false, $"HTTP {(int)respuesta.StatusCode} {respuesta.ReasonPhrase}: {Recortar(cuerpo)}");

            using var json = System.Text.Json.JsonDocument.Parse(cuerpo);
            var token = json.RootElement.TryGetProperty("id_token", out var t) ? t.GetString() : null;
            return string.IsNullOrEmpty(token)
                ? new(identificador, false, $"HTTP {(int)respuesta.StatusCode} pero la respuesta no trae 'id_token': {Recortar(cuerpo)}")
                : new(identificador, true, $"HTTP {(int)respuesta.StatusCode}: autenticación correcta (token de {token.Length} caracteres)");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new(identificador, false, $"sin respuesta en {TiempoLimite.TotalSeconds:0} s");
        }
        catch (HttpRequestException ex)
        {
            return new(identificador, false, (ex.InnerException ?? ex).Message);
        }
        catch (System.Text.Json.JsonException)
        {
            return new(identificador, false, "la respuesta no es JSON válido");
        }
    }

    private static string Recortar(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return "(vacío)";
        var plano = texto.ReplaceLineEndings(" ").Trim();
        return plano.Length <= 200 ? plano : plano[..200] + "...";
    }
}
