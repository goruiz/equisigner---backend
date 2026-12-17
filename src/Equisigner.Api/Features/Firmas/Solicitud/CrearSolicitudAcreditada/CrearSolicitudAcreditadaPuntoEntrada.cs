namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudAcreditada;

public static class CrearSolicitudAcreditadaPuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud/acreditada - Genera una solicitud de firma certificada (acreditada/biometrica).</summary>
    public static RouteGroupBuilder MapCrearSolicitudAcreditadaPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/acreditada", async (CrearSolicitudAcreditadaSolicitudDto solicitud, CrearSolicitudAcreditadaManejador manejador, CancellationToken cancellationToken) =>
            {
                var resultado = await manejador.EjecutarAsync(solicitud, cancellationToken);
                return Results.Created($"/api/equisigner/solicitud/acreditada/{resultado.Id}", resultado);
            })
            .WithName("CrearSolicitudAcreditada")
            .WithSummary("Genera una solicitud de firma certificada (acreditada/biometrica).")
            .Produces<CrearSolicitudAcreditadaRespuestaDto>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
