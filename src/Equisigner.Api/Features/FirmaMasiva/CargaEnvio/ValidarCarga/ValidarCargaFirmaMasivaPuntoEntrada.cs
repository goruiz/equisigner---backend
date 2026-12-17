using Microsoft.AspNetCore.Mvc;

namespace Equisigner.Features.FirmaMasiva.CargaEnvio.ValidarCarga;

/// <summary>
/// Punto de entrada para validar cargas de Firma Masiva.
/// </summary>
public static class ValidarCargaFirmaMasivaPuntoEntrada
{
    /// <summary>
    /// Mapea POST /api/firma-masiva/carga/validar.
    /// </summary>
    public static RouteGroupBuilder MapValidarCargaFirmaMasivaPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/validar", async (
                [FromForm] Guid entidadId,
                IFormFile archivo,
                ValidarCargaFirmaMasivaManejador manejador) =>
                Results.Ok(await manejador.EjecutarAsync(entidadId, archivo)))
            .WithName("ValidarCargaFirmaMasiva")
            .WithSummary("Valida un Excel de Firma Masiva contra los PDFs de la carpeta de entrada.")
            .Produces<ValidarCargaRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .DisableAntiforgery();

        return grupo;
    }
}
