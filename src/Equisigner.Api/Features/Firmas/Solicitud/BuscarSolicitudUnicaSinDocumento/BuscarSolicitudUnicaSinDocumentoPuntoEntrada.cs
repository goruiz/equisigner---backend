using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;

public static class BuscarSolicitudUnicaSinDocumentoPuntoEntrada
{
    /// <summary>GET /api/equisigner/solicitud/unico/{guid}/sin-documento - Equivalente a Gestion/Solicitud/Buscar/Unico/Guid/NoDocumento del legacy.</summary>
    public static RouteGroupBuilder MapBuscarSolicitudUnicaSinDocumentoPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/unico/{guid:guid}/sin-documento", async (Guid guid, BuscarSolicitudUnicaSinDocumentoManejador manejador, CancellationToken cancellationToken) =>
                Results.Ok(await manejador.EjecutarAsync(guid, cancellationToken)))
            .AllowAnonymous()
            .WithName("BuscarSolicitudUnicaSinDocumento")
            .WithSummary("Busca por IdDependiente la solicitud vigente sin documentos, con el contrato legacy.")
            .Produces<RespuestaEnvelopeDto<BuscarSolicitudUnicaSinDocumentoDatosDto>>(StatusCodes.Status200OK);

        return grupo;
    }
}
