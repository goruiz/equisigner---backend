using Equisigner.Features.Firmas.Solicitud.Crear;

namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMaestra;

public static class CrearSolicitudMaestraPuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud/maestra - Genera una solicitud "maestra" de firma electronica.</summary>
    public static RouteGroupBuilder MapCrearSolicitudMaestraPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/maestra", async (CrearSolicitudMaestraSolicitudDto solicitud, CrearSolicitudMaestraManejador manejador) =>
            {
                var respuesta = await manejador.EjecutarAsync(solicitud);
                return Results.Created($"/api/equisigner/solicitud/{respuesta.Id}", respuesta);
            })
            .WithName("CrearSolicitudMaestra")
            .WithSummary("Genera una solicitud maestra de firma electronica (identificacion autogenerada).")
            .Produces<CrearSolicitudRespuestaDto>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
