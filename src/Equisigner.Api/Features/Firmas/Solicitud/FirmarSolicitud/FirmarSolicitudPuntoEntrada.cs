namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud;

public static class FirmarSolicitudPuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud/firmar - Firma una solicitud vigente (con o sin OTP), equivalente a Gestion/Solicitud/Firmar del legacy.</summary>
    public static RouteGroupBuilder MapFirmarSolicitudPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/firmar", async (FirmarSolicitudSolicitudDto solicitud, FirmarSolicitudManejador manejador) =>
            {
                var resultado = await manejador.EjecutarAsync(solicitud);
                return Results.Ok(resultado);
            })
            .AllowAnonymous()
            .WithName("FirmarSolicitud")
            .WithSummary("Firma una solicitud de forma sincrona (con o sin OTP), replicando el contrato publico legacy Gestion/Solicitud/Firmar.")
            .Produces<FirmarSolicitudRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status503ServiceUnavailable);

        return grupo;
    }
}
