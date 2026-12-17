using System.Text.Json;
using System.Text.Json.Serialization;
using Equisigner.Features.Firmas.Solicitud.Crear;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Firmas.Solicitud.RechazarSolicitud;

public static class RechazarSolicitudPuntoEntrada
{
    private static readonly JsonSerializerOptions OpcionesLegacy = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    /// <summary>POST /api/equisigner/solicitud/rechazar - Rechaza una solicitud existente registrando el motivo.</summary>
    public static RouteGroupBuilder MapRechazarSolicitudPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/rechazar", async (RechazarSolicitudSolicitudDto solicitud, RechazarSolicitudManejador manejador, ILoggerFactory fabricaLogger) =>
            {
                try
                {
                    var resultado = await manejador.EjecutarAsync(solicitud);
                    return Results.Json(new CrearSolicitudSobreLegacyDto { Datos = resultado, Codigo = 200, Mensaje = "Éxito" }, OpcionesLegacy);
                }
                catch (Exception excepcion) when (excepcion is ValidacionAppException or ReglaNegocioException or NotFoundAppException)
                {
                    fabricaLogger.CreateLogger("RechazarSolicitudPuntoEntrada").LogWarning(excepcion,
                        "No se pudo rechazar la solicitud de firma por una validacion o configuracion de negocio.");
                    var mensaje = excepcion is ValidacionAppException validacion
                        ? string.Join(" ", validacion.Errores)
                        : excepcion.Message;
                    return Results.Json(new CrearSolicitudSobreLegacyDto { Codigo = 500, Mensaje = mensaje }, OpcionesLegacy);
                }
            })
            .WithName("RechazarSolicitud")
            .AllowAnonymous()
            .WithSummary("Rechaza una solicitud y devuelve el sobre compatible con el legacy.")
            .Produces<CrearSolicitudSobreLegacyDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status500InternalServerError);

        return grupo;
    }
}
