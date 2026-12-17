namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.SubirDocumento;

public static class SubirDocumentoEclisoftPuntoEntrada
{
    /// <summary>POST /api/equisigner/eclisoft/subir-documento — Sube un documento a la solicitud ECLISOFT.</summary>
    public static RouteGroupBuilder MapSubirDocumentoEclisoftPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/subir-documento", async (SubirDocumentoEclisoftSolicitudDto solicitud, SubirDocumentoEclisoftManejador manejador, CancellationToken cancellationToken) =>
            Results.Ok(await manejador.EjecutarAsync(solicitud, cancellationToken)))
            .WithName("SubirDocumentoEclisoft")
            .WithSummary("Sube un documento a la solicitud ECLISOFT identificada por signuuid.")
            .Produces<SubirDocumentoEclisoftRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
