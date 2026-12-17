using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

namespace Equisigner.Features.Firmas.Solicitud.SolicitudDetalle.BuscarSolicitudDetalle;

public static class BuscarSolicitudDetallePuntoEntrada
{
    /// <summary>
    /// GET /api/equisigner/solicitud-detalle — Con <c>solicitudId</c> lista los firmantes de una Solicitud, ordenados por Orden.
    /// Con <c>fechaInicio</c> y <c>fechaFin</c> (mas estado, identificacion, entidad y usuario opcionales) replica el legacy
    /// <c>SolicitudDetalle/Buscar/Completo</c>. Estado y entidad aceptan Guid o identificador legacy numerico.
    /// </summary>
    public static RouteGroupBuilder MapBuscarSolicitudDetallePuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", async (
                Guid? solicitudId,
                DateTime? fechaInicio,
                DateTime? fechaFin,
                string? estado,
                string? identificacion,
                string? entidad,
                string? usuario,
                BuscarSolicitudDetalleManejador manejador,
                BuscarSolicitudDetalleCompletoManejador manejadorCompleto) =>
            {
                if (solicitudId.HasValue)
                    return Results.Ok(await manejador.EjecutarAsync(solicitudId.Value));

                if (!fechaInicio.HasValue || !fechaFin.HasValue)
                    return Results.BadRequest("Debe enviar solicitudId, o fechaInicio y fechaFin.");

                var filtros = new BuscarSolicitudDetalleCompletoSolicitudDto
                {
                    FechaInicio = fechaInicio.Value,
                    FechaFin = fechaFin.Value,
                    Identificacion = identificacion,
                    Usuario = usuario
                };

                if (!string.IsNullOrWhiteSpace(estado))
                {
                    if (Guid.TryParse(estado, out var estadoGuid)) filtros.EstadoId = estadoGuid;
                    else if (long.TryParse(estado, out var estadoLegacy)) filtros.EstadoLegacy = estadoLegacy;
                    else return Results.BadRequest("El campo estado no es un Guid ni un identificador valido.");
                }

                if (!string.IsNullOrWhiteSpace(entidad))
                {
                    if (Guid.TryParse(entidad, out var entidadGuid)) filtros.EntidadId = entidadGuid;
                    else if (long.TryParse(entidad, out var entidadLegacy)) filtros.EntidadLegacy = entidadLegacy;
                    else return Results.BadRequest("El campo entidad no es un Guid ni un identificador valido.");
                }

                var datos = await manejadorCompleto.EjecutarAsync(filtros);
                return Results.Ok(new RespuestaEnvelopeDto<List<BuscarSolicitudDetalleCompletoRespuestaDto>>
                {
                    Codigo = 200,
                    Mensaje = "Éxito",
                    Datos = datos
                });
            })
            .WithName("BuscarSolicitudDetalle")
            .WithSummary("Lista los firmantes (SolicitudDetalle) por solicitud o por rango de fechas.")
            .Produces<List<BuscarSolicitudDetalleRespuestaDto>>()
            .Produces<RespuestaEnvelopeDto<List<BuscarSolicitudDetalleCompletoRespuestaDto>>>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
