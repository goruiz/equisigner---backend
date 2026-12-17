using Microsoft.Extensions.Logging;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.PreFirmar.Infraestructura;
using Equisigner.Core.Utilitarios;
using System.Net.Http.Json;

namespace Equisigner.Features.Firmas.Redireccion.EnviarNotificacionCrmEventos;

/// <summary>
/// Equivalente a los disparadores especificos del legacy que NO dependen de
/// <c>Aplicacion.Metodos</c>: <c>Redireccion.SolicitarExito</c>/<c>SolicitarFallida</c>
/// (Modelos/Solicitud.cs, tras firmar exitosamente o al fallar la firma),
/// <c>Redireccion.NotificarGarantes</c> (Modelos/Solicitud.cs, solo cuando
/// <c>Entidad.Id == ConstantesLegacy.Entidad.Fianzas</c>) y
/// <c>Redireccion.EjecutarFiniquito</c> (solo cuando
/// <c>Entidad.Id == ConstantesLegacy.Entidad.Finiquito</c>).
///
/// SolicitarExito/SolicitarFallida delegan en <c>ConexionExterna.Guardar</c>, por lo que aqui
/// simplemente reutilizan <see cref="EnviarRedireccionCrm.EnviarRedireccionCrmManejador"/> con el
/// estado Firmado/Fallido, respetando la misma exclusion de
/// <c>ConstantesLegacy.Parametros.IdExcepcion</c>.
///
/// NotificarGarantes encola un mensaje JSON <c>{"identificacion": "..."}</c> en la cola de Azure
/// Service Bus configurada en la credencial <c>CONEXIONCOLASAZURENOTIFICARGARANTES</c> (Token =
/// cadena de conexion, Usuario = nombre de cola), igual que <c>ConexionExterna.NotificarGarantes</c>.
///
/// EjecutarFiniquito reemplaza <c>[ID]</c>/<c>%5bID%5d</c> en la URL de la credencial
/// <c>EJECUTARFINIQUITO</c> y ejecuta un GET simple, igual que
/// <c>ConexionExterna.EjecutarFiniquito</c>.
///
/// Todas las operaciones son best-effort: los fallos se registran en el log y nunca interrumpen
/// el flujo principal de la solicitud, igual que el legacy.
/// </summary>
public class EnviarNotificacionCrmEventosManejador(
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IColaPreFirmaClient colaClient,
    IHttpClientFactory httpClientFactory,
    ILogger<EnviarNotificacionCrmEventosManejador> logger)
{
    private const string IdentificadorColaNotificarGarantes = "CONEXIONCOLASAZURENOTIFICARGARANTES";
    private const string IdentificadorEjecutarFiniquito = "EJECUTARFINIQUITO";
    private const string IdentificadorProcesarFormularioEpower = "SUBIRGESTORDOCUMENTALEPOWER";
    private const string IdentificadorProcesarFormularioProveedorMdm = "INSERTARESTADOFORMULARIOPROVEEDORMDM";

    /// <summary>Equivalente a <c>Redireccion.NotificarGarantes</c>: encola un evento para el sub-sistema de Garantes.</summary>
    public async Task NotificarGarantesAsync(string identificacion, CancellationToken cancellationToken = default)
    {
        try
        {
            var credenciales = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorColaNotificarGarantes, cancellationToken);
            if (credenciales is null || string.IsNullOrWhiteSpace(credenciales.Token) || string.IsNullOrWhiteSpace(credenciales.Usuario))
            {
                logger.LogWarning("No se encontro la credencial {Identificador} para notificar garantes.", IdentificadorColaNotificarGarantes);
                return;
            }

            var mensajeJson = System.Text.Json.JsonSerializer.Serialize(new { identificacion });
            await colaClient.EnviarMensajeAsync(credenciales.Token, credenciales.Usuario, mensajeJson, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo notificar a garantes para la identificacion {Identificacion}.", identificacion);
        }
    }

    /// <summary>Equivalente a <c>Redireccion.EjecutarFiniquito</c>: dispara el evento de finiquito ejecutado.</summary>
    public async Task EjecutarFiniquitoAsync(string codigo, CancellationToken cancellationToken = default)
    {
        try
        {
            var credenciales = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorEjecutarFiniquito, cancellationToken);
            if (credenciales is null || string.IsNullOrWhiteSpace(credenciales.Url))
            {
                logger.LogWarning("No se encontro la credencial {Identificador} para ejecutar finiquito.", IdentificadorEjecutarFiniquito);
                return;
            }

            var url = credenciales.Url
                .Replace("[ID]", codigo)
                .Replace("%5bID%5d", codigo, StringComparison.OrdinalIgnoreCase)
                .Replace("&amp;", "&");

            var httpClient = httpClientFactory.CreateClient();
            using var respuesta = await httpClient.GetAsync(url, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo ejecutar el finiquito para el codigo {Codigo}.", codigo);
        }
    }

    /// <summary>
    /// Equivalente a <c>Redireccion.ProcesarFormularioEpower</c>/<c>ConexionExterna.ProcesarFormularioEpower</c>
    /// del legacy: dispara (via GET) el procesamiento del formulario en el gestor documental de Epower
    /// para la entidad Fianzas, tras una firma exitosa.
    /// </summary>
    public async Task ProcesarFormularioEpowerAsync(string identificacion, Guid entidadId, CancellationToken cancellationToken = default)
    {
        try
        {
            var credenciales = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorProcesarFormularioEpower, cancellationToken);
            if (credenciales is null || string.IsNullOrWhiteSpace(credenciales.Url))
            {
                logger.LogWarning("No se encontro la credencial {Identificador} para procesar el formulario Epower.", IdentificadorProcesarFormularioEpower);
                return;
            }

            var url = $"{credenciales.Url}{identificacion}&entidad={entidadId}";

            var httpClient = httpClientFactory.CreateClient();
            httpClient.DefaultRequestHeaders.Clear();
            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("apikey", credenciales.Token);
            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("sesa-key", credenciales.Token2);

            using var respuesta = await httpClient.GetAsync(url, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo procesar el formulario Epower para la identificacion {Identificacion}.", identificacion);
        }
    }

    /// <summary>
    /// Equivalente a <c>Redireccion.ProcesarFormularioProveedorMdm</c>/<c>ConexionExterna.ProcesarFormularioProveedorMdm</c>
    /// del legacy: actualiza (via PATCH) el estado del formulario de proveedor en el sistema MDM.
    /// </summary>
    public async Task ProcesarFormularioProveedorMdmAsync(string identificacion, int estadoSolicitud, CancellationToken cancellationToken = default)
    {
        try
        {
            var credenciales = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorProcesarFormularioProveedorMdm, cancellationToken);
            if (credenciales is null || string.IsNullOrWhiteSpace(credenciales.Url))
            {
                logger.LogWarning("No se encontro la credencial {Identificador} para procesar el formulario de proveedor MDM.", IdentificadorProcesarFormularioProveedorMdm);
                return;
            }

            var url = credenciales.Url.Replace("{identificacion}", identificacion);

            var httpClient = httpClientFactory.CreateClient();
            httpClient.DefaultRequestHeaders.Clear();
            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("apikey", credenciales.Token);
            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("api-key-formularios-vinculacion", credenciales.Token2);

            using var mensaje = new HttpRequestMessage(HttpMethod.Patch, url)
            {
                Content = JsonContent.Create(new { estado = estadoSolicitud })
            };

            using var respuesta = await httpClient.SendAsync(mensaje, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo procesar el formulario de proveedor MDM para la identificacion {Identificacion}.", identificacion);
        }
    }
}
