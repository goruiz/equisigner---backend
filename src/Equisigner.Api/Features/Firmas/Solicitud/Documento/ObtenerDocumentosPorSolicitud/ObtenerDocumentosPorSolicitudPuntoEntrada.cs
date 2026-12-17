namespace Equisigner.Features.Firmas.Solicitud.Documento.ObtenerDocumentosPorSolicitud;

public static class ObtenerDocumentosPorSolicitudPuntoEntrada
{
    /// <summary>GET /api/equisigner/documento?solicitudId={id} — Lista los metadatos de los documentos asociados a una Solicitud.</summary>
    public static RouteGroupBuilder MapObtenerDocumentosPorSolicitudPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", async (Guid solicitudId, ObtenerDocumentosPorSolicitudManejador manejador) =>
            Results.Ok(await manejador.EjecutarAsync(solicitudId)))
            .WithName("ObtenerDocumentosPorSolicitud")
            .WithSummary("Lista los metadatos de los documentos asociados a una Solicitud.")
            .Produces<List<ObtenerDocumentosPorSolicitudRespuestaDto>>();

        return grupo;
    }
}
