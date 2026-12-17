namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitudDetalle;

public static class FirmarSolicitudDetallePuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud-detalle/firmar - Equivalente a Gestion/Solicitud/Detalle/Firmar del legacy.</summary>
    public static RouteGroupBuilder MapFirmarSolicitudDetallePuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/firmar", async (FirmarSolicitudDetalleSolicitudDto solicitud, FirmarSolicitudDetalleManejador manejador) =>
            {
                var resultado = await manejador.EjecutarAsync(solicitud);
                return Results.Ok(resultado);
            })
            .AllowAnonymous()
            .WithName("FirmarSolicitudDetalle")
            .WithSummary("Firma un detalle de solicitud masiva, replicando el contrato legacy Gestion/Solicitud/Detalle/Firmar.")
            .Produces<FirmarSolicitudDetalleRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status503ServiceUnavailable);

        return grupo;
    }
}
