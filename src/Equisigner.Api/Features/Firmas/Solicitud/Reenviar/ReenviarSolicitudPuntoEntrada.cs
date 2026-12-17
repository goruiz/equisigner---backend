namespace Equisigner.Features.Firmas.Solicitud.Reenviar;

/// <summary>Endpoint para reenviar una solicitud individual pendiente.</summary>
public static class ReenviarSolicitudPuntoEntrada
{
    /// <summary>Registra POST /api/equisigner/solicitud/{guid}/reenviar.</summary>
    public static RouteGroupBuilder MapReenviarSolicitudPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/{guid:guid}/reenviar", async (Guid guid, ReenviarSolicitudManejador manejador, CancellationToken cancellationToken) =>
            Results.Ok(await manejador.EjecutarAsync(guid, cancellationToken)))
            .WithName("ReenviarSolicitud")
            .WithSummary("Reenvia al correo registrado el enlace de una solicitud individual pendiente y vigente.")
            .Produces<ReenviarSolicitudRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status500InternalServerError)
            .Produces(StatusCodes.Status503ServiceUnavailable);

        return grupo;
    }
}
