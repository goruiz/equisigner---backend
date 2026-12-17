using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnica;

public static class BuscarSolicitudUnicaPuntoEntrada
{
    /// <summary>GET /api/equisigner/solicitud/unico?guid= - Equivalente a Gestion/Solicitud/Buscar/Unico/Guid del legacy.</summary>
    public static RouteGroupBuilder MapBuscarSolicitudUnicaPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/unico", async (Guid guid, BuscarSolicitudUnicaManejador manejador, CancellationToken cancellationToken) =>
                Results.Ok(await manejador.EjecutarAsync(guid, cancellationToken)))
            .AllowAnonymous()
            .WithName("BuscarSolicitudUnica")
            .WithSummary("Busca por IdDependiente la solicitud vigente con sus documentos (lista de cadenas Base64), con el contrato legacy.")
            .Produces<RespuestaEnvelopeDto<BuscarSolicitudUnicaDatosDto>>(StatusCodes.Status200OK);

        return grupo;
    }
}
