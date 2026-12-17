using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Equisigner.Infrastructure.Persistence;
using System.Net.Http.Json;

namespace Equisigner.Features.Firmas.Redireccion.EnviarRedireccionSolicitud;

/// <summary>
/// Equivalente al legacy <c>Redireccion.Enviar</c> (Modelos/Redireccion.cs): ejecuta el callback
/// HTTP hacia la <c>UrlRedireccion</c> configurada en la <c>AplicacionEntidad</c> asociada a la
/// Entidad de la solicitud, informando el resultado del evento (creacion, firma, rechazo, etc.).
///
/// NOTA DE ALCANCE: esta iteracion migra unicamente el callback simple de redireccion
/// (POST a <c>Aplicacion.UrlRedireccion</c>). El legacy tambien despacha, segun
/// <c>Aplicacion.Metodos</c>, hacia 4 sub-sistemas CRM externos distintos
/// (Formulario UAF, Documentos Electronicos, Polizas Electronicas, Autorizacion de Debito;
/// ver <c>ConexionExterna.Guardar</c>/<c>GuardarEstadoXxx</c> en el legacy). Esos sub-sistemas
/// NO se migran en esta iteracion por no contar aun con sus endpoints/credenciales portados;
/// quedan pendientes para una iteracion futura.
///
/// Se ejecuta en modo best-effort: cualquier fallo se registra en el log pero nunca interrumpe
/// el flujo principal de la solicitud.
/// </summary>
public class EnviarRedireccionSolicitudManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IHttpClientFactory httpClientFactory,
    ILogger<EnviarRedireccionSolicitudManejador> logger)
{
    public async Task EjecutarAsync(EnviarRedireccionSolicitudSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

            var entidad = await dbContext.EntidadesFirma
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == solicitud.EntidadId, cancellationToken);

            if (entidad is null)
            {
                logger.LogWarning(
                    "No se pudo enviar la redireccion de la solicitud {SolicitudId}: no se encontro la Entidad {EntidadId}.",
                    solicitud.SolicitudId, solicitud.EntidadId);
                return;
            }

            var aplicacion = await dbContext.Aplicaciones
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == entidad.AplicacionId, cancellationToken);

            if (aplicacion is null || string.IsNullOrWhiteSpace(aplicacion.UrlRedireccion))
            {
                logger.LogWarning(
                    "No se pudo enviar la redireccion de la solicitud {SolicitudId}: la Aplicacion {AplicacionId} no tiene UrlRedireccion configurada.",
                    solicitud.SolicitudId, entidad.AplicacionId);
                return;
            }

            // Replica la seleccion de idUnico/lookupkey del legacy segun TipoDocumentoEnvio,
            // usando el codigo unico de la aplicacion cuando esta disponible.
            var idUnico = entidad.TipoDocumentoEnvio switch
            {
                1 => solicitud.Identificacion,
                _ => solicitud.Codigo ?? solicitud.Identificacion
            };

            var uniqueId = solicitud.IdDependiente.ToString();

            var url = $"{aplicacion.UrlRedireccion}?lookupkey={solicitud.Identificacion}" +
                      $"&idAplicacion={entidad.AplicacionId}&outcome={solicitud.Resultado}" +
                      $"&idUnico={idUnico}&uniqueid={uniqueId}";

            var cuerpo = new
            {
                EvidenceId = uniqueId,
                Kind = solicitud.Resultado,
                AdditionalData = new { OutCome = solicitud.Resultado },
                IdUnico = idUnico
            };

            var clienteHttp = httpClientFactory.CreateClient();
            using var respuesta = await clienteHttp.PostAsJsonAsync(url, cuerpo, cancellationToken);

            if (!respuesta.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "La redireccion de la solicitud {SolicitudId} respondio con codigo {StatusCode}.",
                    solicitud.SolicitudId, (int)respuesta.StatusCode);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar la redireccion de la solicitud {SolicitudId}.", solicitud.SolicitudId);
        }
    }
}
