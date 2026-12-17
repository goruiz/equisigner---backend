using Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoSolicitud;
using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

namespace Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoGuidSolicitud;

public static class BuscarUltimoEstadoGuidSolicitudPuntoEntrada
{
    /// <summary>
    /// GET /api/equisigner/solicitud/ultimo-estado/{guid} — equivalente al legacy <c>Solicitud/Buscar/Ultimo/Estado/Guid</c>.
    /// Responde siempre HTTP 200; el resultado logico viaja en <c>codigo</c>.
    /// </summary>
    public static RouteGroupBuilder MapBuscarUltimoEstadoGuidSolicitudPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/ultimo-estado/{guid:guid}", async (Guid guid, BuscarUltimoEstadoGuidSolicitudManejador manejador, CancellationToken cancellationToken) =>
                Results.Ok(await manejador.EjecutarAsync(guid, cancellationToken)))
            .AllowAnonymous()
            .WithName("BuscarUltimoEstadoGuidSolicitud")
            .WithSummary("Busca la ultima solicitud firmada o rechazada por guid dependiente (compatible con el legacy).")
            .Produces<RespuestaEnvelopeDto<BuscarUltimoEstadoSolicitudDatosDto>>();

        return grupo;
    }
}
