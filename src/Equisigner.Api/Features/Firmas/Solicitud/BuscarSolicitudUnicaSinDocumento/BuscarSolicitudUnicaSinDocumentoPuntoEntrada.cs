namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;

public static class BuscarSolicitudUnicaSinDocumentoPuntoEntrada
{
    /// <summary>GET /api/equisigner/solicitud/unico/{guid}/sin-documento - Solicitud vigente de un IdDependiente, sin documentos.</summary>
    public static RouteGroupBuilder MapBuscarSolicitudUnicaSinDocumentoPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/unico/{guid:guid}/sin-documento", async (Guid guid, BuscarSolicitudUnicaSinDocumentoManejador manejador, CancellationToken cancellationToken) =>
                Results.Ok(await manejador.EjecutarAsync(guid, cancellationToken)))
            .AllowAnonymous()
            .WithName("BuscarSolicitudUnicaSinDocumento")
            .WithSummary("Busca por IdDependiente la solicitud vigente sin documentos.")
            .Produces<BuscarSolicitudUnicaSinDocumentoRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
