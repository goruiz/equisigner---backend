namespace Equisigner.Features.FirmaMasiva.EntidadFirma.ObtenerEntidadFirmaPorId;

/// <summary>
/// Punto de entrada del detalle de una entidad de firma.
/// </summary>
public static class ObtenerEntidadFirmaPorIdPuntoEntrada
{
    /// <summary>
    /// Mapea GET /api/firma-masiva/entidades/{id}.
    /// </summary>
    /// <param name="grupo">Grupo de rutas de entidades de firma.</param>
    /// <returns>El grupo con el endpoint registrado.</returns>
    public static RouteGroupBuilder MapObtenerEntidadFirmaPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo
            .MapGet("/{id:guid}", async (Guid id, ObtenerEntidadFirmaPorIdManejador manejador) =>
                Results.Ok(await manejador.EjecutarAsync(id)))
            .WithName("ObtenerEntidadFirmaPorId")
            .WithSummary("Obtiene una entidad de firma por su identificador.")
            .Produces<ObtenerEntidadFirmaPorIdRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
