using System.Text.Json;
using System.Text.Json.Serialization;

namespace Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoSolicitud;

public static class BuscarUltimoEstadoSolicitudPuntoEntrada
{
    private static readonly JsonSerializerOptions OpcionesLegacy = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    /// <summary>
    /// GET /api/equisigner/solicitud/ultimo-estado — equivalente al legacy <c>Solicitud/Buscar/Ultimo/Estado</c>.
    /// Responde siempre HTTP 200; el resultado logico viaja en <c>codigo</c>.
    /// </summary>
    public static RouteGroupBuilder MapBuscarUltimoEstadoSolicitudPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/ultimo-estado", async (string identificacion, long entidad, long? subEntidad, BuscarUltimoEstadoSolicitudManejador manejador, CancellationToken cancellationToken) =>
                Results.Json(await manejador.EjecutarAsync(identificacion, entidad, subEntidad, cancellationToken), OpcionesLegacy))
            .AllowAnonymous()
            .WithName("BuscarUltimoEstadoSolicitud")
            .WithSummary("Busca el ultimo estado de la solicitud por identificacion, entidad y subentidad (compatible con el legacy).")
            .Produces<BuscarUltimoEstadoSobreLegacyDto>();

        return grupo;
    }
}
