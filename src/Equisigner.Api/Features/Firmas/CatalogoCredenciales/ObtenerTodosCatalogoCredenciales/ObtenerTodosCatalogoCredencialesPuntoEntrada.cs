namespace Equisigner.Features.Firmas.CatalogoCredenciales.ObtenerTodosCatalogoCredenciales;

public static class ObtenerTodosCatalogoCredencialesPuntoEntrada
{
    /// <summary>GET /api/equisigner/catalogo-credencial - Lista todas las credenciales de integración externa no eliminadas.</summary>
    public static RouteGroupBuilder MapObtenerTodosCatalogoCredencialesPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", async (ObtenerTodosCatalogoCredencialesManejador manejador) =>
            {
                var resultado = await manejador.EjecutarAsync();
                return Results.Ok(resultado);
            })
            .WithName("ObtenerTodosCatalogoCredenciales")
            .WithSummary("Lista todas las credenciales de integración externa no eliminadas.")
            .Produces<List<ObtenerTodosCatalogoCredencialesRespuestaDto>>(StatusCodes.Status200OK);

        return grupo;
    }
}
