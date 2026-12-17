namespace Equisigner.Features.Firmas.SolicitudDetalle.Reenviar;

public static class ReenviarSolicitudDetallePuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud-detalle/{guid}/reenviar — Reenvia la notificacion de una solicitud detalle guardada y no valida.</summary>
    public static RouteGroupBuilder MapReenviarSolicitudDetallePuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/{guid:guid}/reenviar", async (Guid guid, string emailPrincipal, string emailNotificacion, ReenviarSolicitudDetalleManejador manejador, CancellationToken cancellationToken) =>
            Results.Ok(await manejador.EjecutarAsync(guid, emailPrincipal, emailNotificacion, cancellationToken)))
            .WithName("ReenviarSolicitudDetalle")
            .WithSummary("Reenvia la notificacion por correo de una solicitud detalle guardada y no valida.")
            .Produces<ReenviarSolicitudDetalleRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
