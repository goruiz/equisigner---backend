namespace Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoSolicitud;

public static class BuscarUltimoEstadoSolicitudPuntoEntrada
{
    /// <summary>GET /api/equisigner/solicitud/ultimo-estado?identificacion=&amp;entidadId=&amp;subEntidadId= - Última solicitud con su cliente y documentos.</summary>
    public static RouteGroupBuilder MapBuscarUltimoEstadoSolicitudPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/ultimo-estado", async (string identificacion, Guid entidadId, Guid? subEntidadId, BuscarUltimoEstadoSolicitudManejador manejador, CancellationToken cancellationToken) =>
                Results.Ok(await manejador.EjecutarAsync(identificacion, entidadId, subEntidadId, cancellationToken)))
            .AllowAnonymous()
            .WithName("BuscarUltimoEstadoSolicitud")
            .WithSummary("Busca el último estado de la solicitud por identificación, entidad y sub-entidad.")
            .Produces<BuscarUltimoEstadoSolicitudRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
