using Microsoft.AspNetCore.Mvc;
using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

namespace Equisigner.Features.Firmas.Solicitud.AnularSolicitud;

public static class AnularSolicitudPuntoEntrada
{
    /// <summary>
    /// POST /api/equisigner/solicitud/anular?identificacion=&amp;entidadId=&amp;subEntidadId= - Equivalente a
    /// Gestion/Solicitud/Anular del legacy. Siempre HTTP 200 con el sobre { codigo, mensaje, datos }.
    /// </summary>
    public static RouteGroupBuilder MapAnularSolicitudPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/anular", async ([AsParameters] AnularSolicitudSolicitudDto solicitud, AnularSolicitudManejador manejador) =>
                Results.Ok(await manejador.EjecutarAsync(solicitud)))
            .WithName("AnularSolicitud")
            .WithSummary("Anula la ultima solicitud vigente de una Identificacion en una Entidad, creando una nueva solicitud con estado Cancelado.")
            .Produces<RespuestaEnvelopeDto<AnularSolicitudRespuestaDto>>(StatusCodes.Status200OK);

        return grupo;
    }

    /// <summary>
    /// POST /api/equisigner/solicitud/anular/guid?guid= - Equivalente a Gestion/Solicitud/Anular/Guid del legacy.
    /// Siempre HTTP 200 con el sobre { codigo, mensaje, datos }.
    /// </summary>
    public static RouteGroupBuilder MapAnularSolicitudGuidPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/anular/guid", async ([AsParameters] AnularSolicitudGuidSolicitudDto solicitud, AnularSolicitudManejador manejador) =>
                Results.Ok(await manejador.EjecutarPorGuidAsync(solicitud)))
            .WithName("AnularSolicitudGuid")
            .WithSummary("Anula una solicitud puntual identificada por su Id, creando una nueva solicitud con estado Cancelado.")
            .Produces<RespuestaEnvelopeDto<AnularSolicitudRespuestaDto>>(StatusCodes.Status200OK);

        return grupo;
    }
}
