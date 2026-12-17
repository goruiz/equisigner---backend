namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.CrearSolicitud;

public static class CrearSolicitudEclisoftPuntoEntrada
{
    /// <summary>POST /api/equisigner/eclisoft/crear-solicitud — Crea la solicitud de firma en ECLISOFT.</summary>
    public static RouteGroupBuilder MapCrearSolicitudEclisoftPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/crear-solicitud", async (CrearSolicitudEclisoftSolicitudDto solicitud, CrearSolicitudEclisoftManejador manejador, CancellationToken cancellationToken) =>
            Results.Ok(await manejador.EjecutarAsync(solicitud, cancellationToken)))
            .WithName("CrearSolicitudEclisoft")
            .WithSummary("Crea la solicitud de firma en ECLISOFT.")
            .Produces<CrearSolicitudEclisoftRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
