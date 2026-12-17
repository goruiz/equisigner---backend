namespace Equisigner.Features.FirmaMasiva.Envios.ObtenerLotePorId;

/// <summary>
/// Punto de entrada para consultar un lote de Firma Masiva.
/// </summary>
public static class ObtenerLoteFirmaMasivaPorIdPuntoEntrada
{
    /// <summary>
    /// Mapea GET /api/firma-masiva/envios/{id}.
    /// </summary>
    public static RouteGroupBuilder MapObtenerLoteFirmaMasivaPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo
            .MapGet("/{id:guid}", async (Guid id, ObtenerLoteFirmaMasivaPorIdManejador manejador) =>
                Results.Ok(await manejador.EjecutarAsync(id)))
            .WithName("ObtenerLoteFirmaMasivaPorId")
            .WithSummary("Obtiene un lote de Firma Masiva con sus filas.")
            .Produces<ObtenerLoteFirmaMasivaPorIdRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
