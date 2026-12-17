namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.Firmar;

public static class FirmarEclisoftPuntoEntrada
{
    /// <summary>POST /api/equisigner/eclisoft/firmar — Ejecuta la firma del documento en ECLISOFT con el OTP indicado.</summary>
    public static RouteGroupBuilder MapFirmarEclisoftPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/firmar", async (FirmarEclisoftSolicitudDto solicitud, FirmarEclisoftManejador manejador, CancellationToken cancellationToken) =>
            Results.Ok(await manejador.EjecutarAsync(solicitud, cancellationToken)))
            .WithName("FirmarEclisoft")
            .WithSummary("Ejecuta la firma del documento en ECLISOFT con el OTP y las posiciones de firma indicadas.")
            .Produces<FirmarEclisoftRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
