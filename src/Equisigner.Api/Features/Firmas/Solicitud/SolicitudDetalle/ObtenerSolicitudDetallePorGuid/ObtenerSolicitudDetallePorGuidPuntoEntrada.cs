using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

namespace Equisigner.Features.Firmas.Solicitud.SolicitudDetalle.ObtenerSolicitudDetallePorGuid;

public static class ObtenerSolicitudDetallePorGuidPuntoEntrada
{
    /// <summary>GET /api/equisigner/solicitud-detalle/{id} — Retorna el detalle de un firmante con la solicitud maestra y sus documentos.</summary>
    public static RouteGroupBuilder MapObtenerSolicitudDetallePorGuidPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/{id:guid}", async (Guid id, ObtenerSolicitudDetallePorGuidManejador manejador) =>
        {
            var resultado = await manejador.EjecutarAsync(id);

            // Compatibilidad con el legacy Gestion/Solicitud/Detalle/Buscar/Guid: siempre HTTP 200
            // con sobre { codigo, mensaje, datos }.
            return Results.Ok(resultado is not null
                ? new RespuestaEnvelopeDto<ObtenerSolicitudDetallePorGuidRespuestaDto>
                {
                    Codigo = 200,
                    Mensaje = "Éxito",
                    Datos = resultado
                }
                : new RespuestaEnvelopeDto<ObtenerSolicitudDetallePorGuidRespuestaDto>
                {
                    Codigo = 404,
                    Mensaje = "No se encontro el documento con el codigo solicitado",
                    Datos = null
                });
        })
            .AllowAnonymous()
            .WithName("ObtenerSolicitudDetallePorGuid")
            .WithSummary("Obtiene el detalle de un firmante individual (SolicitudDetalle) con su solicitud maestra y documentos.")
            .Produces<RespuestaEnvelopeDto<ObtenerSolicitudDetallePorGuidRespuestaDto>>();

        return grupo;
    }
}
