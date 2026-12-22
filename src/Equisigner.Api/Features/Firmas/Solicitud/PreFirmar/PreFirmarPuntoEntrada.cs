namespace Equisigner.Features.Firmas.Solicitud.PreFirmar;

public static class PreFirmarPuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud/pre-firmar - Encola la firma asíncrona de una solicitud individual. Responde 202.</summary>
    public static RouteGroupBuilder MapPreFirmarPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/pre-firmar", async (PreFirmarSolicitudDto datos, PreFirmarManejador manejador, CancellationToken cancellationToken) =>
            {
                await manejador.EjecutarAsync(datos, cancellationToken);
                return Results.Accepted();
            })
            .WithName("PreFirmarSolicitud")
            .WithSummary("Encola la firma asíncrona de una solicitud individual en Azure Service Bus.")
            .AllowAnonymous()
            .Produces(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }

    /// <summary>POST /api/equisigner/solicitud/pre-firmar-masivos - Encola la firma asíncrona masiva de un SolicitudDetalle. Responde 202.</summary>
    public static RouteGroupBuilder MapPreFirmarMasivosPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/pre-firmar-masivos", async (PreFirmarMasivoSolicitudDto datos, PreFirmarMasivosManejador manejador, CancellationToken cancellationToken) =>
            {
                await manejador.EjecutarAsync(datos, cancellationToken);
                return Results.Accepted();
            })
            .WithName("PreFirmarSolicitudMasivos")
            .WithSummary("Encola la firma asíncrona masiva de un SolicitudDetalle en Azure Service Bus.")
            .AllowAnonymous()
            .Produces(StatusCodes.Status202Accepted)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
