namespace Equisigner.Features.FirmaMasiva.CargaEnvio.Entrada;

/// <summary>
/// Punto de entrada para consultar la carpeta única de entrada.
/// </summary>
public static class ObtenerEntradaFirmaMasivaPuntoEntrada
{
    /// <summary>
    /// Mapea GET /api/firma-masiva/carga/entrada.
    /// </summary>
    public static RouteGroupBuilder MapObtenerEntradaFirmaMasivaPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/entrada", async (Guid entidadId, ObtenerEntradaFirmaMasivaManejador manejador) =>
                Results.Ok(await manejador.EjecutarAsync(entidadId)))
            .WithName("ObtenerEntradaFirmaMasiva")
            .WithSummary("Obtiene el resumen de la carpeta de entrada de una entidad.")
            .Produces<ObtenerEntradaFirmaMasivaRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
