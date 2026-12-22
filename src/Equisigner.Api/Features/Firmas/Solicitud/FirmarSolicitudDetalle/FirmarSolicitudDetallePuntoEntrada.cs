namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitudDetalle;

public static class FirmarSolicitudDetallePuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud-detalle/firmar - Firma el detalle (firmante) de una solicitud masiva.</summary>
    public static RouteGroupBuilder MapFirmarSolicitudDetallePuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/firmar", async (FirmarSolicitudDetalleSolicitudDto solicitud, FirmarSolicitudDetalleManejador manejador, CancellationToken cancellationToken) =>
                Results.Ok(await manejador.EjecutarAsync(solicitud, cancellationToken)))
            .AllowAnonymous()
            .WithName("FirmarSolicitudDetalle")
            .WithSummary("Firma un detalle de solicitud masiva. Es idempotente: si ya está firmado devuelve el detalle firmado.")
            .Produces<FirmarSolicitudDetalleRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status503ServiceUnavailable);

        return grupo;
    }
}
