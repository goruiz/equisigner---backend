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
/// Equivalente al legacy <c>ConexionExterna.Guardar</c> (Modelos/ConexionExterna.cs): despacha
/// el evento de estado de una Solicitud hacia los sub-sistemas CRM externos configurados en
/// <c>Aplicacion.Metodos</c> (lista separada por coma):
/// "1" = Formulario UAF, "2" = Documentos Electronicos, "3" = Polizas Electronicas,
/// "5" = Autorizacion de Debito.
///
/// NOTA DE ALCANCE: el metodo "4" (NotificarGarantes, via Azure Service Bus) y
/// "EjecutarFiniquito" del legacy NO forman parte de <c>Aplicacion.Metodos</c> y no se migran
/// en este manejador; se abordaran en una iteracion futura junto a sus disparadores especificos.
///
/// Se ejecuta en modo best-effort: cualquier fallo en un sub-sistema se registra en el log pero
/// nunca interrumpe el flujo principal de la solicitud, igual que el legacy (try/catch por
/// sub-sistema con registro en Logs).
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

    /// <summary>
    /// Equivalente a modeloRedireccion.Solicitar/SolicitarRechazo/SolicitarExito/SolicitarFallida
    /// del legacy: resuelve la Aplicacion asociada a la Entidad, respeta la exclusion de
    /// <c>ConstantesLegacy.Parametros.IdExcepcion</c> y despacha hacia los sub-sistemas CRM
    /// configurados en <c>Aplicacion.Metodos</c>. Best-effort: nunca lanza excepciones.
    /// </summary>
    public async Task EjecutarParaSolicitudAsync(
        BddEquisignerContext dbContext,
        EntidadFirmaEntidad entidad,
        SolicitudEntidad solicitud,
        long estadoIdLegacy,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var entidadIdLegacy = await dbContext.EntidadesFirma
                .AsNoTracking()
                .Where(e => e.Id == entidad.Id)
                .Select(e => e.IdLegacy)
                .FirstOrDefaultAsync(cancellationToken);

            if (entidadIdLegacy == ConstantesLegacy.Parametros.IdExcepcion)
                return;

            var aplicacion = await dbContext.Aplicaciones
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == entidad.AplicacionId, cancellationToken);

            if (aplicacion is null || string.IsNullOrWhiteSpace(aplicacion.Metodos))
                return;

            var aplicacionIdLegacy = await dbContext.Aplicaciones
                .AsNoTracking()
                .Where(a => a.Id == aplicacion.Id)
                .Select(a => a.IdLegacy)
                .FirstOrDefaultAsync(cancellationToken) ?? 0;

            long? subEntidadIdLegacy = null;
            if (solicitud.SubEntidadId.HasValue)
            {
                subEntidadIdLegacy = await dbContext.EntidadesFirma
                    .AsNoTracking()
                    .Where(e => e.Id == solicitud.SubEntidadId.Value)
                    .Select(e => e.IdLegacy)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            var datosCrm = new EnviarRedireccionCrmSolicitudDto
            {
                EntidadId = entidad.Id,
                EntidadIdLegacy = entidadIdLegacy ?? 0,
                SubEntidadIdLegacy = subEntidadIdLegacy,
                AplicacionIdLegacy = aplicacionIdLegacy,
                EstadoIdLegacy = estadoIdLegacy,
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

    /// <summary>Equivalente a <c>ConexionExterna.GuardarEstadoFormularioUaf</c>.</summary>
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
                cod_estado_form_uaf = solicitud.EstadoIdLegacy,
                fecha_vig_form = solicitud.FechaVigencia.ToString("yyyy-MM-dd HH:mm:ss"),
                id_evicertia_form = solicitud.IdDependiente.ToString(),
                url_evicertia_form = solicitud.UrlFirma,
                tipo_formulario = 0,
                email_notificacion = solicitud.Email,
                tipo_entidad = solicitud.EntidadIdLegacy,
                subtipo_entidad = solicitud.SubEntidadIdLegacy ?? 0
            };

            await EnviarPostAsync(credenciales.Url, credenciales.Token, cuerpo, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo despachar el estado de Formulario UAF para la solicitud {IdDependiente}.", solicitud.IdDependiente);
        }
    }

    /// <summary>Equivalente a <c>ConexionExterna.GuardarEstadoDocumentosElectronicos</c>.</summary>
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
                idAplicacion = solicitud.AplicacionIdLegacy,
                fechaEstado = fechaActual,
                codigoEstado = solicitud.EstadoIdLegacy,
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

    /// <summary>Equivalente a <c>ConexionExterna.GuardarEstadoPolizasElectronicas</c>.</summary>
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
                id_aplicacion = solicitud.AplicacionIdLegacy,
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

    /// <summary>Equivalente a <c>ConexionExterna.GuardarEstadoAutorizacionDebito</c> (usa GET, no POST).</summary>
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

            var url = $"{credenciales.Url}?id={solicitud.Codigo}&estado={solicitud.EstadoIdLegacy}";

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
