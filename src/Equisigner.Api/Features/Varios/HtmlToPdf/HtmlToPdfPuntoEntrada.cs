namespace Equisigner.Features.Varios.HtmlToPdf;

public static class HtmlToPdfPuntoEntrada
{
    /// <summary>POST /api/varios/html-to-pdf — Convierte contenido HTML a PDF (Base64).</summary>
    public static RouteGroupBuilder MapHtmlToPdfPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/html-to-pdf", async (HtmlToPdfSolicitudDto solicitud, HtmlToPdfManejador manejador, CancellationToken cancellationToken) =>
            Results.Ok(await manejador.EjecutarAsync(solicitud, cancellationToken)))
            .WithName("HtmlToPdf")
            .WithSummary("Convierte contenido HTML a PDF y retorna el binario en Base64.")
            .Produces<HtmlToPdfRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
