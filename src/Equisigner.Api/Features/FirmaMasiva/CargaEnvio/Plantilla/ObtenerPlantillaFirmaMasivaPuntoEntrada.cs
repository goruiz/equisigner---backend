namespace Equisigner.Features.FirmaMasiva.CargaEnvio.Plantilla;

/// <summary>
/// Punto de entrada para descargar la plantilla de Firma Masiva.
/// </summary>
public static class ObtenerPlantillaFirmaMasivaPuntoEntrada
{
    /// <summary>
    /// Mapea GET /api/firma-masiva/carga/plantilla.
    /// </summary>
    public static RouteGroupBuilder MapObtenerPlantillaFirmaMasivaPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/plantilla", (ObtenerPlantillaFirmaMasivaManejador manejador) =>
        {
            var resultado = manejador.EjecutarAsync();
            return Results.File(resultado.Contenido, resultado.TipoContenido, resultado.NombreArchivo);
        })
        .WithName("ObtenerPlantillaFirmaMasiva")
        .WithSummary("Descarga la plantilla Excel para Firma Masiva.")
        .Produces(StatusCodes.Status200OK);

        return grupo;
    }
}
