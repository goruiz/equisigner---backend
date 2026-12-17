namespace Equisigner.Features.Firmas.Entidad.ObtenerTodosEntidades;

public static class ObtenerTodosEntidadesPuntoEntrada
{
    /// <summary>GET /api/equisigner/entidad — Retorna el catalogo completo de configuraciones de entidad de firma.</summary>
    public static RouteGroupBuilder MapObtenerTodosEntidadesPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", async (ObtenerTodosEntidadesManejador manejador) =>
            Results.Ok(await manejador.EjecutarAsync()))
            .WithName("ObtenerTodosEntidades")
            .WithSummary("Obtiene el catalogo completo de configuraciones de entidad de firma (Equisigner).")
            .Produces<List<ObtenerTodosEntidadesRespuestaDto>>();

        return grupo;
    }
}
