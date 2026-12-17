namespace Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

public static class ObtenerSolicitudPorGuidPuntoEntrada
{
    /// <summary>GET /api/equisigner/solicitud/{id} — Retorna el detalle completo de una solicitud de firma por su Id (Guid).</summary>
    public static RouteGroupBuilder MapObtenerSolicitudPorGuidPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/{id:guid}", async (Guid id, ObtenerSolicitudPorGuidManejador manejador) =>
        {
            var resultado = await manejador.EjecutarAsync(id);

            // Compatibilidad con el legacy Gestion/Solicitud/Buscar/Guid (Modelos/Solicitud.cs):
            // siempre HTTP 200 con sobre { codigo, mensaje, datos }, ya que el front Angular
            // legado (aceptacion/rechazo/firma.component.ts) valida "resultado.codigo == 200"
            // y no maneja codigos HTTP distintos de 200.
            return resultado is not null
                ? Results.Ok(new RespuestaEnvelopeDto<ObtenerSolicitudPorGuidDatosDto>
                {
                    Codigo = 200,
                    Mensaje = "Éxito",
                    Datos = resultado
                })
                : Results.Ok(new RespuestaEnvelopeDto<ObtenerSolicitudPorGuidDatosDto>
                {
                    Codigo = 404,
                    Mensaje = "No se encontro el documento con el codigo solicitado",
                    Datos = null
                });
        })
            .WithName("ObtenerSolicitudPorGuid")
            .WithSummary("Obtiene el detalle completo de una solicitud de firma por su Id.")
            .AllowAnonymous()
            .Produces<RespuestaEnvelopeDto<ObtenerSolicitudPorGuidDatosDto>>();

        return grupo;
    }
}
