namespace Equisigner.Features.Firmas.Solicitud.PreFirmar;

public static class PreFirmarPuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud/pre-firmar - Encola la firma asincrona de una solicitud individual.</summary>
    public static RouteGroupBuilder MapPreFirmarPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/pre-firmar", async (PreFirmarSolicitudDto datos, PreFirmarManejador manejador) =>
            {
                var respuesta = await manejador.EjecutarAsync(datos);
                return Results.Ok(respuesta);
            })
            .WithName("PreFirmarSolicitud")
            .WithSummary("Encola la firma asincrona de una solicitud individual en Azure Service Bus.")
            .Produces<ObtenerSolicitudPorGuid.RespuestaEnvelopeDto<bool>>(StatusCodes.Status200OK)
            .AllowAnonymous()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }

    /// <summary>POST /api/equisigner/solicitud/pre-firmar-masivos - Encola la firma asincrona masiva de un SolicitudDetalle.</summary>
    public static RouteGroupBuilder MapPreFirmarMasivosPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/pre-firmar-masivos", async (PreFirmarMasivoSolicitudDto datos, PreFirmarMasivosManejador manejador) =>
            {
                var respuesta = await manejador.EjecutarAsync(datos);
                return Results.Ok(respuesta);
            })
            .WithName("PreFirmarSolicitudMasivos")
            .WithSummary("Encola la firma asincrona masiva de un SolicitudDetalle en Azure Service Bus.")
            .Produces<ObtenerSolicitudPorGuid.RespuestaEnvelopeDto<bool>>(StatusCodes.Status200OK)
            .AllowAnonymous()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
