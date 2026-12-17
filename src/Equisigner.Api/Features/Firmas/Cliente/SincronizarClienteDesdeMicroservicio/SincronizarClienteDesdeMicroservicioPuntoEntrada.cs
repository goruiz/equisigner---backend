namespace Equisigner.Features.Firmas.Cliente.SincronizarClienteDesdeMicroservicio;

public static class SincronizarClienteDesdeMicroservicioPuntoEntrada
{
    /// <summary>
    /// POST /api/equisigner/cliente/sincronizar-microservicio - Consulta el microservicio
    /// externo de clientes y sincroniza (upsert) el resultado en la BD local. Equivalente a
    /// ConsultaMicroservicio del legacy Equisigner.
    /// </summary>
    public static RouteGroupBuilder MapSincronizarClienteDesdeMicroservicioPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/sincronizar-microservicio", async (
            SincronizarClienteDesdeMicroservicioSolicitudDto solicitud,
            SincronizarClienteDesdeMicroservicioManejador manejador) =>
                Results.Ok(await manejador.EjecutarAsync(solicitud)))
            .WithName("SincronizarClienteDesdeMicroservicio")
            .WithSummary("Consulta el microservicio externo de clientes y sincroniza el resultado localmente.")
            .Produces<SincronizarClienteDesdeMicroservicioRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
