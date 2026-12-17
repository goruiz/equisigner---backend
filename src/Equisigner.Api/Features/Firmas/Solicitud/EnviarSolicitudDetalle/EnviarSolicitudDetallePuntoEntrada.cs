using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

namespace Equisigner.Features.Firmas.Solicitud.EnviarSolicitudDetalle;

public static class EnviarSolicitudDetallePuntoEntrada
{
    /// <summary>GET /api/equisigner/solicitud-detalle/enviar - Equivalente a Gestion/Solicitud/Detalle/Enviar del legacy.</summary>
    public static RouteGroupBuilder MapEnviarSolicitudDetallePuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/enviar", async (Guid guidAnterior, Guid guidDocumento, Guid guid, EnviarSolicitudDetalleManejador manejador, CancellationToken cancellationToken) =>
                Results.Ok(await manejador.EjecutarAsync(guidAnterior, guidDocumento, guid, cancellationToken)))
            .AllowAnonymous()
            .WithName("EnviarSolicitudDetalle")
            .WithSummary("Envia la solicitud de firma al siguiente firmante pendiente (por Orden) de una solicitud masiva.")
            .Produces<RespuestaEnvelopeDto<EnviarSolicitudDetalleDatosDto>>(StatusCodes.Status200OK);

        return grupo;
    }
}
