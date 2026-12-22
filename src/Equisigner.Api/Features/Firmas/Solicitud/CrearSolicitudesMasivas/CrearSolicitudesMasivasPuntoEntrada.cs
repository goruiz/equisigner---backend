using Equisigner.Features.Firmas.Solicitud.Crear;

namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudesMasivas;

public static class CrearSolicitudesMasivasPuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud/generar-masivo - Genera un lote de solicitudes completas.</summary>
    public static RouteGroupBuilder MapCrearSolicitudesMasivasPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/generar-masivo", async (List<CrearSolicitudSolicitudDto> solicitudes, CrearSolicitudesMasivasManejador manejador) =>
                Results.Ok(await manejador.EjecutarAsync(solicitudes)))
            .WithName("CrearSolicitudesMasivas")
            .WithSummary("Genera un lote de solicitudes completas, reportando el resultado por cada elemento.")
            .Produces<ResultadoMasivoDto<CrearSolicitudRespuestaDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Add(builder => builder.Metadata.Add(new Microsoft.AspNetCore.Mvc.DisableRequestSizeLimitAttribute()));

        return grupo;
    }
}
