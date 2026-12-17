namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.SubirImagen;

public static class SubirImagenEclisoftPuntoEntrada
{
    /// <summary>POST /api/equisigner/eclisoft/subir-imagen — Genera y sube la imagen QR a la solicitud ECLISOFT.</summary>
    public static RouteGroupBuilder MapSubirImagenEclisoftPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/subir-imagen", async (SubirImagenEclisoftSolicitudDto solicitud, SubirImagenEclisoftManejador manejador, CancellationToken cancellationToken) =>
            Results.Ok(await manejador.EjecutarAsync(solicitud, cancellationToken)))
            .WithName("SubirImagenEclisoft")
            .WithSummary("Genera el QR local y lo sube a la solicitud ECLISOFT identificada por signuuid.")
            .Produces<SubirImagenEclisoftRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
