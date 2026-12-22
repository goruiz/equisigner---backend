namespace Equisigner.Features.Firmas.Solicitud.SolicitudDetalle.BuscarSolicitudDetalle;

public static class BuscarSolicitudDetallePuntoEntrada
{
    /// <summary>GET /api/equisigner/solicitud-detalle?solicitudId= — Lista los firmantes de una solicitud, ordenados por Orden.</summary>
    /// <remarks>
    /// GET /api/equisigner/solicitud-detalle/completo?fechaInicio=&amp;fechaFin=&amp;estadoId=&amp;identificacion=&amp;entidadId=&amp;usuario= —
    /// lista los firmantes por rango de fechas, con su solicitud maestra y cliente.
    /// </remarks>
    public static RouteGroupBuilder MapBuscarSolicitudDetallePuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", async (Guid solicitudId, BuscarSolicitudDetalleManejador manejador) =>
                Results.Ok(await manejador.EjecutarAsync(solicitudId)))
            .WithName("BuscarSolicitudDetalle")
            .WithSummary("Lista los firmantes (SolicitudDetalle) de una solicitud.")
            .Produces<List<BuscarSolicitudDetalleRespuestaDto>>();

        grupo.MapGet("/completo", async (
                DateTime fechaInicio,
                DateTime fechaFin,
                Guid? estadoId,
                Guid? entidadId,
                string? identificacion,
                string? usuario,
                BuscarSolicitudDetalleCompletoManejador manejador) =>
                Results.Ok(await manejador.EjecutarAsync(new BuscarSolicitudDetalleCompletoSolicitudDto
                {
                    FechaInicio = fechaInicio,
                    FechaFin = fechaFin,
                    EstadoId = estadoId,
                    EntidadId = entidadId,
                    Identificacion = identificacion,
                    Usuario = usuario
                })))
            .WithName("BuscarSolicitudDetalleCompleto")
            .WithSummary("Lista los firmantes por rango de fechas, con su solicitud maestra y cliente.")
            .Produces<List<BuscarSolicitudDetalleCompletoRespuestaDto>>();

        return grupo;
    }
}
