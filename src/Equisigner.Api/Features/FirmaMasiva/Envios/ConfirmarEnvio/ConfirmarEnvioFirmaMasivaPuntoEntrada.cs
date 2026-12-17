using Equisigner.Core.Seguridad;
using Microsoft.AspNetCore.Mvc;

namespace Equisigner.Features.FirmaMasiva.Envios.ConfirmarEnvio;

/// <summary>
/// Punto de entrada para confirmar el envío de una carga de Firma Masiva.
/// </summary>
public static class ConfirmarEnvioFirmaMasivaPuntoEntrada
{
    /// <summary>
    /// Mapea POST /api/firma-masiva/envios.
    /// </summary>
    public static RouteGroupBuilder MapConfirmarEnvioFirmaMasivaPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/", async (
                [FromForm] ConfirmarEnvioFirmaMasivaSolicitudDto solicitud,
                IUsuarioActual usuarioActual,
                ConfirmarEnvioFirmaMasivaManejador manejador) =>
            {
                var email = usuarioActual.ObtenerEmail();
                var usuarioId = usuarioActual.ObtenerId();

                return Results.Ok(await manejador.EjecutarAsync(solicitud, email, usuarioId));
            })
            .WithName("ConfirmarEnvioFirmaMasiva")
            .WithSummary("Confirma el envío de una carga validada y crea un lote de Firma Masiva.")
            .Produces<ConfirmarEnvioFirmaMasivaRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .DisableAntiforgery();

        return grupo;
    }
}
