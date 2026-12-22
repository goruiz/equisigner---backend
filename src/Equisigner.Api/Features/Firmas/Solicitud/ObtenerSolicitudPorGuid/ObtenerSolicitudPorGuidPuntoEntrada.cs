namespace Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

public static class ObtenerSolicitudPorGuidPuntoEntrada
{
    /// <summary>GET /api/equisigner/solicitud/{id} — Retorna el detalle completo de una solicitud de firma por su Id (Guid).</summary>
    public static RouteGroupBuilder MapObtenerSolicitudPorGuidPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/{id:guid}", async (Guid id, ObtenerSolicitudPorGuidManejador manejador, CancellationToken cancellationToken) =>
                Results.Ok(await manejador.EjecutarAsync(id, cancellationToken)))
            .WithName("ObtenerSolicitudPorGuid")
            .WithSummary("Obtiene el detalle completo de una solicitud de firma por su Id.")
            .AllowAnonymous()
            .Produces<ObtenerSolicitudPorGuidRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
