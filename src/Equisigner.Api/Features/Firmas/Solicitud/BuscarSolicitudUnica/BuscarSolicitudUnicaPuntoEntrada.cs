namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnica;

public static class BuscarSolicitudUnicaPuntoEntrada
{
    /// <summary>GET /api/equisigner/solicitud/unico?guid= - Solicitud vigente de un IdDependiente con sus documentos.</summary>
    public static RouteGroupBuilder MapBuscarSolicitudUnicaPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/unico", async (Guid guid, BuscarSolicitudUnicaManejador manejador, CancellationToken cancellationToken) =>
                Results.Ok(await manejador.EjecutarAsync(guid, cancellationToken)))
            .AllowAnonymous()
            .WithName("BuscarSolicitudUnica")
            .WithSummary("Busca por IdDependiente la solicitud vigente con sus documentos (lista de cadenas Base64).")
            .Produces<BuscarSolicitudUnicaRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
