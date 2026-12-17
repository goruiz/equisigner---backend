namespace Equisigner.Features.Firmas.Solicitud.FallarSolicitud;

public static class FallarSolicitudPuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud/fallar - Registra una firma fallida, creando una nueva solicitud con estado Fallido.</summary>
    public static RouteGroupBuilder MapFallarSolicitudPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/fallar", async (FallarSolicitudSolicitudDto solicitud, FallarSolicitudManejador manejador) =>
            {
                var resultado = await manejador.EjecutarAsync(solicitud);
                return Results.Ok(resultado);
            })
            .WithName("FallarSolicitud")
            .WithSummary("Registra una firma fallida, creando una nueva solicitud con estado Fallido.")
            .Produces<FallarSolicitudRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
