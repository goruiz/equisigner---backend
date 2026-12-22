namespace Equisigner.Features.Firmas.Solicitud.EnviarSolicitudDetalle;

public static class EnviarSolicitudDetallePuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud-detalle/enviar?guidDocumento=&amp;guid= - Envía la solicitud al siguiente firmante pendiente.</summary>
    public static RouteGroupBuilder MapEnviarSolicitudDetallePuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/enviar", async (Guid guidDocumento, Guid guid, EnviarSolicitudDetalleManejador manejador, CancellationToken cancellationToken) =>
            {
                var siguiente = await manejador.EjecutarAsync(guidDocumento, guid, cancellationToken);
                return siguiente is null ? Results.NoContent() : Results.Ok(siguiente);
            })
            .AllowAnonymous()
            .WithName("EnviarSolicitudDetalle")
            .WithSummary("Envía la solicitud de firma al siguiente firmante pendiente (por Orden) de una solicitud masiva. 204 si ya no quedan pendientes.")
            .Produces<EnviarSolicitudDetalleRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status204NoContent);

        return grupo;
    }
}
