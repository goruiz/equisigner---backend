namespace Equisigner.Features.Firmas.Solicitud.RechazarSolicitud;

public static class RechazarSolicitudPuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud/rechazar - Rechaza una solicitud existente registrando el motivo.</summary>
    /// <remarks>Endpoint anonimo: quien rechaza es el firmante, que accede solo con el enlace de firma.</remarks>
    public static RouteGroupBuilder MapRechazarSolicitudPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/rechazar", async (RechazarSolicitudSolicitudDto solicitud, RechazarSolicitudManejador manejador) =>
                Results.Ok(await manejador.EjecutarAsync(solicitud)))
            .WithName("RechazarSolicitud")
            .AllowAnonymous()
            .WithSummary("Rechaza una solicitud y devuelve la solicitud de rechazo creada.")
            .Produces<RechazarSolicitudRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
