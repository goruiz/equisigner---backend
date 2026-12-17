namespace Equisigner.Features.FirmaMasiva.Envios.ObtenerLotesPaginado;

/// <summary>
/// Punto de entrada del listado paginado de lotes de Firma Masiva (bandeja).
/// </summary>
public static class ObtenerLotesFirmaMasivaPaginadoPuntoEntrada
{
    /// <summary>
    /// Mapea GET /api/firma-masiva/envios.
    /// </summary>
    public static RouteGroupBuilder MapObtenerLotesFirmaMasivaPaginadoPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo
            .MapGet("/", async (
                    [AsParameters] ObtenerLotesFirmaMasivaPaginadoSolicitudDto solicitud,
                    ObtenerLotesFirmaMasivaPaginadoManejador manejador) =>
                Results.Ok(await manejador.EjecutarAsync(solicitud)))
            .WithName("ObtenerLotesFirmaMasivaPaginado")
            .WithSummary("Lista los lotes de Firma Masiva con filtros y paginación.")
            .Produces<ObtenerLotesFirmaMasivaPaginadoRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
