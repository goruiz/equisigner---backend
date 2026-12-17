namespace Equisigner.Features.Firmas.Aplicacion.ObtenerTodosAplicaciones;

public static class ObtenerTodosAplicacionesPuntoEntrada
{
    /// <summary>GET /api/equisigner/aplicacion — Catálogo de aplicaciones activas (solo lectura).</summary>
    public static RouteGroupBuilder MapObtenerTodosAplicacionesPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", async (ObtenerTodosAplicacionesManejador manejador) =>
            Results.Ok(await manejador.EjecutarAsync()))
            .WithName("ObtenerTodosAplicaciones")
            .WithSummary("Obtiene el catálogo de aplicaciones activas de Equisigner.")
            .Produces<IEnumerable<ObtenerTodosAplicacionesRespuestaDto>>();

        return grupo;
    }
}
