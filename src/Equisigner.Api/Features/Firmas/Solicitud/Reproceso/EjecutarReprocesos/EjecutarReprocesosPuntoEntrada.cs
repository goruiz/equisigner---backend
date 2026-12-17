namespace Equisigner.Features.Firmas.Solicitud.Reproceso.EjecutarReprocesos;

public static class EjecutarReprocesosPuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud/reprocesos/ejecutar - Reenvia a Azure Service Bus todos los reprocesos pendientes.</summary>
    public static RouteGroupBuilder MapEjecutarReprocesosPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/reprocesos/ejecutar", async (EjecutarReprocesosManejador manejador) =>
            {
                var resultado = await manejador.EjecutarAsync();
                return Results.Ok(resultado);
            })
            .WithName("EjecutarReprocesos")
            .WithSummary("Reenvia a Azure Service Bus todos los reprocesos pendientes con estado Reprocesar.")
            .Produces<EjecutarReprocesosRespuestaDto>(StatusCodes.Status200OK);

        return grupo;
    }
}
