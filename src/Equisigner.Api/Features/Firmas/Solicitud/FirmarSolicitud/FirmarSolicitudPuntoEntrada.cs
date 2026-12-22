namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud;

public static class FirmarSolicitudPuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud/firmar - Firma una solicitud vigente (con o sin OTP).</summary>
    public static RouteGroupBuilder MapFirmarSolicitudPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/firmar", async (FirmarSolicitudSolicitudDto solicitud, FirmarSolicitudManejador manejador, CancellationToken cancellationToken) =>
                Results.Ok(await manejador.EjecutarAsync(solicitud, cancellationToken)))
            .AllowAnonymous()
            .WithName("FirmarSolicitud")
            .WithSummary("Firma una solicitud de forma síncrona (con o sin OTP). Es idempotente: si ya está firmada devuelve la solicitud firmada.")
            .Produces<FirmarSolicitudRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status503ServiceUnavailable);

        return grupo;
    }
}
