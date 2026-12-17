namespace Equisigner.Features.FirmaMasiva.EntidadFirma.ObtenerEntidadesFirma;

/// <summary>
/// Punto de entrada del catálogo de entidades de firma.
/// </summary>
public static class ObtenerEntidadesFirmaPuntoEntrada
{
    /// <summary>
    /// Mapea GET /api/firma-masiva/entidades.
    /// </summary>
    /// <param name="grupo">Grupo de rutas de entidades de firma.</param>
    /// <returns>El grupo con el endpoint registrado.</returns>
    public static RouteGroupBuilder MapObtenerEntidadesFirmaPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo
            .MapGet("/", async (string? buscar, ObtenerEntidadesFirmaManejador manejador) =>
                Results.Ok(await manejador.EjecutarAsync(buscar)))
            .WithName("ObtenerEntidadesFirma")
            .WithSummary("Obtiene el catálogo de tipos de documento disponibles para firma.")
            .Produces<List<ObtenerEntidadesFirmaRespuestaDto>>(StatusCodes.Status200OK);

        return grupo;
    }
}
