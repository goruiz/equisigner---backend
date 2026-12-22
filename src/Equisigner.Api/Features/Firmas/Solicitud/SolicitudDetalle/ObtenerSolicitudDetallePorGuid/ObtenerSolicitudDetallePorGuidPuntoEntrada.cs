namespace Equisigner.Features.Firmas.Solicitud.SolicitudDetalle.ObtenerSolicitudDetallePorGuid;

public static class ObtenerSolicitudDetallePorGuidPuntoEntrada
{
    /// <summary>GET /api/equisigner/solicitud-detalle/{id} — Retorna el detalle de un firmante con la solicitud maestra y sus documentos.</summary>
    public static RouteGroupBuilder MapObtenerSolicitudDetallePorGuidPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/{id:guid}", async (Guid id, ObtenerSolicitudDetallePorGuidManejador manejador, CancellationToken cancellationToken) =>
                Results.Ok(await manejador.EjecutarAsync(id, cancellationToken)))
            .AllowAnonymous()
            .WithName("ObtenerSolicitudDetallePorGuid")
            .WithSummary("Obtiene el detalle de un firmante individual (SolicitudDetalle) con su solicitud maestra y documentos.")
            .Produces<ObtenerSolicitudDetallePorGuidRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
