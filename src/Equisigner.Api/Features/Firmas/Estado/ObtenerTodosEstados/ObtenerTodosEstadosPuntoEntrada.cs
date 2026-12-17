namespace Equisigner.Features.Firmas.Estado.ObtenerTodosEstados;

public static class ObtenerTodosEstadosPuntoEntrada
{
    /// <summary>GET /api/equisigner/estado — Retorna el catálogo completo de estados.</summary>
    public static RouteGroupBuilder MapObtenerTodosEstadosPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", async (ObtenerTodosEstadosManejador manejador) =>
            Results.Ok(await manejador.EjecutarAsync()))
            .WithName("ObtenerTodosEstados")
            .WithSummary("Obtiene el catálogo completo de estados (Equisigner).")
            .Produces<List<ObtenerTodosEstadosRespuestaDto>>();

        return grupo;
    }
}
