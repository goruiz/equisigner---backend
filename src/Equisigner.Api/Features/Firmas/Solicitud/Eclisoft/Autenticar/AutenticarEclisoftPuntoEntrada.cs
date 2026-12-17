namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.Autenticar;

public static class AutenticarEclisoftPuntoEntrada
{
    /// <summary>POST /api/equisigner/eclisoft/autenticar — Autentica contra ECLISOFT y retorna el id_token.</summary>
    public static RouteGroupBuilder MapAutenticarEclisoftPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/autenticar", async (AutenticarEclisoftSolicitudDto solicitud, AutenticarEclisoftManejador manejador, CancellationToken cancellationToken) =>
            Results.Ok(await manejador.EjecutarAsync(solicitud, cancellationToken)))
            .WithName("AutenticarEclisoft")
            .WithSummary("Autentica contra ECLISOFT y retorna el id_token.")
            .Produces<AutenticarEclisoftRespuestaDto>();

        return grupo;
    }
}
