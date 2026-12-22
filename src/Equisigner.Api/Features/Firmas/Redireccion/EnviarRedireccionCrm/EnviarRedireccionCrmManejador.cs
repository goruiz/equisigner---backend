using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Firmas.Solicitud;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Utilitarios;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Equisigner.Features.Firmas.Redireccion.EnviarRedireccionCrm;

/// <summary>
/// Despacha el evento de estado de una solicitud hacia los sistemas CRM externos configurados en
/// <c>Aplicacion.Metodos</c> (lista separada por coma): "1" = Formulario UAF, "2" = Documentos Electronicos,
/// "3" = Polizas Electronicas, "5" = Autorizacion de Debito.
///
/// Se ejecuta en modo best-effort: cualquier fallo en un sistema se registra en el log pero nunca interrumpe
/// el flujo principal de la solicitud.
/// </summary>
public class EnviarRedireccionCrmManejador(
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IHttpClientFactory httpClientFactory,
    ILogger<EnviarRedireccionCrmManejador> logger)
{
    private const string MetodoFormularioUaf = "1";
    private const string MetodoDocumentosElectronicos = "2";
    private const string MetodoPolizasElectronicas = "3";
    private const string MetodoAutorizacionDebito = "5";

    private const string IdentificadorFormularioUaf = "INSERTARESTADOFORMULARIOUAF";
    private const string IdentificadorDocumentosElectronicos = "INSERTARESTADODOCUMENTOSELECTRONICOS";
    private const string IdentificadorPolizasElectronicas = "INSERTARESTADOPOLIZA";
    private const string IdentificadorAutorizacionDebito = "INSERTARESTADOFORMULARIODEBITO";

    private static readonly IReadOnlyDictionary<string, long> CodigosEstadoCrm = new Dictionary<string, long>
    {
        [CodigosCatalogo.Estados.Guardado] = 1,
        [CodigosCatalogo.Estados.Cancelado] = 2,
        [CodigosCatalogo.Estados.Fallido] = 4,
        [CodigosCatalogo.Estados.Rechazado] = 5,
        [CodigosCatalogo.Estados.Firmado] = 6,
        [CodigosCatalogo.Estados.Enviado] = 8,
        [CodigosCatalogo.Estados.Reprocesar] = 14,
        [CodigosCatalogo.Estados.ReprocesadoExitoso] = 15,
        [CodigosCatalogo.Estados.ReprocesadoFallido] = 16,
        [CodigosCatalogo.Estados.ReprocesadoEnviado] = 17,
        [CodigosCatalogo.Estados.ReprocesarFinanzas] = 18,
        [CodigosCatalogo.Estados.ReprocesarFinanzasExitoso] = 19
    };

    /// <summary>
    /// Resuelve la aplicacion de la entidad, respeta la exclusion de <see cref="ConstantesNegocio.Parametros.CodigoEntidadExcluidaCrm"/>
    /// y despacha hacia los sistemas CRM configurados en <c>Aplicacion.Metodos</c>. Best-effort: nunca lanza excepciones.
    /// </summary>
    /// <param name="codigoEstado">Codigo del estado (<see cref="CodigosCatalogo.Estados"/>) que origina el despacho.</param>
    public async Task EjecutarParaSolicitudAsync(
        BddEquisignerContext dbContext,
        EntidadFirmaEntidad entidad,
        SolicitudEntidad solicitud,
        string codigoEstado,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (entidad.Codigo == ConstantesNegocio.Parametros.CodigoEntidadExcluidaCrm)
                return;

            var aplicacion = await dbContext.Aplicaciones
                .AsNoTracking()
                .Where(a => a.Id == entidad.AplicacionId)
                .Select(a => new { a.Metodos, a.CodigoIntegracion })
                .FirstOrDefaultAsync(cancellationToken);

            if (aplicacion is null || string.IsNullOrWhiteSpace(aplicacion.Metodos))
                return;

            long? subEntidadCodigoIntegracion = null;
            if (solicitud.SubEntidadId.HasValue)
            {
                subEntidadCodigoIntegracion = await dbContext.EntidadesFirma
                    .AsNoTracking()
                    .Where(e => e.Id == solicitud.SubEntidadId.Value)
                    .Select(e => e.CodigoIntegracion)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            var datosCrm = new EnviarRedireccionCrmSolicitudDto
            {
                EntidadId = entidad.Id,
                EntidadCodigoIntegracion = entidad.CodigoIntegracion ?? 0,
                SubEntidadCodigoIntegracion = subEntidadCodigoIntegracion,
                AplicacionCodigoIntegracion = aplicacion.CodigoIntegracion ?? 0,
                EstadoCodigoCrm = CodigoEstadoCrm(codigoEstado),
                TipoDocumentoEnvio = entidad.TipoDocumentoEnvio,
                Identificacion = solicitud.Identificacion,
                Codigo = solicitud.Codigo,
                IdDependiente = solicitud.IdDependiente,
                UrlFirma = solicitud.UrlFirma,
                Email = solicitud.Email,
                FechaIngreso = solicitud.FechaIngreso,
                FechaVigencia = solicitud.FechaVigencia
            };

            await EjecutarAsync(datosCrm, aplicacion.Metodos, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo despachar el evento CRM para la solicitud {IdDependiente}.", solicitud.IdDependiente);
        }
    }

    /// <summary>Codigo numerico del estado que los sistemas CRM ya esperan.</summary>
    private static long CodigoEstadoCrm(string codigoEstado) =>
        CodigosEstadoCrm.TryGetValue(codigoEstado, out var codigo)
            ? codigo
            : throw new InvalidOperationException($"El estado '{codigoEstado}' no tiene codigo CRM.");

    public async Task EjecutarAsync(EnviarRedireccionCrmSolicitudDto solicitud, string? metodos, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(metodos))
            return;

        var tipos = metodos.Split(',');

        foreach (var tipo in tipos)
        {
            var tipoNormalizado = tipo.Trim();

            if (tipoNormalizado == MetodoFormularioUaf)
                await GuardarEstadoFormularioUafAsync(solicitud, cancellationToken);

            if (tipoNormalizado == MetodoDocumentosElectronicos)
                await GuardarEstadoDocumentosElectronicosAsync(solicitud, cancellationToken);

            if (tipoNormalizado == MetodoPolizasElectronicas)
                await GuardarEstadoPolizasElectronicasAsync(solicitud, cancellationToken);

            if (tipoNormalizado == MetodoAutorizacionDebito)
                await GuardarEstadoAutorizacionDebitoAsync(solicitud, cancellationToken);
        }
    }

    /// <summary>Notifica el estado al Formulario UAF.</summary>
    private async Task GuardarEstadoFormularioUafAsync(EnviarRedireccionCrmSolicitudDto solicitud, CancellationToken cancellationToken)
    {
        try
        {
            var credenciales = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorFormularioUaf, cancellationToken);
            if (credenciales is null || string.IsNullOrWhiteSpace(credenciales.Url))
            {
                logger.LogWarning("No se encontro la credencial {Identificador} para el despacho CRM de Formulario UAF.", IdentificadorFormularioUaf);
                return;
            }

            var cuerpo = new
            {
                nro_doc = solicitud.Identificacion,
                fecha_estado = solicitud.FechaIngreso.ToString("yyyy-MM-dd HH:mm:ss"),
                cod_estado_form_uaf = solicitud.EstadoCodigoCrm,
                fecha_vig_form = solicitud.FechaVigencia.ToString("yyyy-MM-dd HH:mm:ss"),
                id_evicertia_form = solicitud.IdDependiente.ToString(),
                url_evicertia_form = solicitud.UrlFirma,
                tipo_formulario = 0,
                email_notificacion = solicitud.Email,
                tipo_entidad = solicitud.EntidadCodigoIntegracion,
                subtipo_entidad = solicitud.SubEntidadCodigoIntegracion ?? 0
            };

            await EnviarPostAsync(credenciales.Url, credenciales.Token, cuerpo, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo despachar el estado de Formulario UAF para la solicitud {IdDependiente}.", solicitud.IdDependiente);
        }
    }

    /// <summary>Notifica el estado a Documentos Electronicos.</summary>
    private async Task GuardarEstadoDocumentosElectronicosAsync(EnviarRedireccionCrmSolicitudDto solicitud, CancellationToken cancellationToken)
    {
        try
        {
            var credenciales = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorDocumentosElectronicos, cancellationToken);
            if (credenciales is null || string.IsNullOrWhiteSpace(credenciales.Url))
            {
                logger.LogWarning("No se encontro la credencial {Identificador} para el despacho CRM de Documentos Electronicos.", IdentificadorDocumentosElectronicos);
                return;
            }

            var idUnico = solicitud.TipoDocumentoEnvio == 1 ? solicitud.Identificacion : solicitud.Codigo ?? solicitud.Identificacion;
            var fechaActual = DateTime.Now.ToString("yyyy-MM-dd hh:mm:ss");

            var cuerpo = new
            {
                idUnico,
                idAplicacion = solicitud.AplicacionCodigoIntegracion,
                fechaEstado = fechaActual,
                codigoEstado = solicitud.EstadoCodigoCrm,
                idEvicertia = solicitud.IdDependiente.ToString(),
                urlEvicertia = solicitud.UrlFirma,
                emailNotificacion = solicitud.Email,
                snIngresadoEpower = false,
                masivo = string.Empty,
                fechaVigencia = fechaActual,
                nombreEstado = string.Empty,
                nombreAplicacion = string.Empty,
                numeroDocumento = solicitud.Identificacion
            };

            await EnviarPostAsync(credenciales.Url, credenciales.Token, cuerpo, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo despachar el estado de Documentos Electronicos para la solicitud {IdDependiente}.", solicitud.IdDependiente);
        }
    }

    /// <summary>Notifica el estado a Polizas Electronicas.</summary>
    private async Task GuardarEstadoPolizasElectronicasAsync(EnviarRedireccionCrmSolicitudDto solicitud, CancellationToken cancellationToken)
    {
        try
        {
            var credenciales = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorPolizasElectronicas, cancellationToken);
            if (credenciales is null || string.IsNullOrWhiteSpace(credenciales.Url))
            {
                logger.LogWarning("No se encontro la credencial {Identificador} para el despacho CRM de Polizas Electronicas.", IdentificadorPolizasElectronicas);
                return;
            }

            var idPv = int.TryParse(solicitud.Codigo, out var codigoNumerico) ? codigoNumerico : 0;

            var cuerpo = new
            {
                id_estado = 7,
                id_pv = idPv,
                fecha_ingreso = DateTime.Now.ToString("yyyy-MM-dd hh:mm:ss"),
                id_evicertia = solicitud.IdDependiente.ToString(),
                url_evicertia = solicitud.UrlFirma,
                txt_obs = string.Empty,
                url_adicional = string.Empty,
                id_aplicacion = solicitud.AplicacionCodigoIntegracion,
                enviado_epower = 0,
                email_cliente = solicitud.Email,
                notifica_mail = 1
            };

            await EnviarPostAsync(credenciales.Url, credenciales.Token, cuerpo, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo despachar el estado de Polizas Electronicas para la solicitud {IdDependiente}.", solicitud.IdDependiente);
        }
    }

    /// <summary>Notifica el estado de Autorizacion de Debito (usa GET, no POST).</summary>
    private async Task GuardarEstadoAutorizacionDebitoAsync(EnviarRedireccionCrmSolicitudDto solicitud, CancellationToken cancellationToken)
    {
        try
        {
            var credenciales = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorAutorizacionDebito, cancellationToken);
            if (credenciales is null || string.IsNullOrWhiteSpace(credenciales.Url))
            {
                logger.LogWarning("No se encontro la credencial {Identificador} para el despacho CRM de Autorizacion de Debito.", IdentificadorAutorizacionDebito);
                return;
            }

            var url = $"{credenciales.Url}?id={solicitud.Codigo}&estado={solicitud.EstadoCodigoCrm}";

            var cliente = httpClientFactory.CreateClient();
            if (!string.IsNullOrWhiteSpace(credenciales.Token))
                cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", credenciales.Token);

            using var respuesta = await cliente.GetAsync(url, cancellationToken);

            if (!respuesta.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "El despacho CRM de Autorizacion de Debito para la solicitud {IdDependiente} respondio con codigo {StatusCode}.",
                    solicitud.IdDependiente, (int)respuesta.StatusCode);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo despachar el estado de Autorizacion de Debito para la solicitud {IdDependiente}.", solicitud.IdDependiente);
        }
    }

    private async Task EnviarPostAsync(string url, string? token, object cuerpo, CancellationToken cancellationToken)
    {
        var cliente = httpClientFactory.CreateClient();
        if (!string.IsNullOrWhiteSpace(token))
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var respuesta = await cliente.PostAsJsonAsync(url, cuerpo, cancellationToken);

        if (!respuesta.IsSuccessStatusCode)
        {
            var contenido = await respuesta.Content.ReadAsStringAsync(cancellationToken);
            logger.LogWarning(
                "El despacho CRM hacia {Url} respondio con codigo {StatusCode}: {Contenido}",
                url, (int)respuesta.StatusCode, contenido);
        }
    }
}
