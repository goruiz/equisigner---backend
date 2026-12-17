namespace Equisigner.Features.Firmas.CatalogoCredenciales.ObtenerCatalogoCredencialPorId;

public static class ObtenerCatalogoCredencialPorIdPuntoEntrada
{
    /// <summary>GET /api/equisigner/catalogo-credencial/{id} - Obtiene una credencial de integración externa por su Id.</summary>
    public static RouteGroupBuilder MapObtenerCatalogoCredencialPorIdPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/{id:guid}", async (Guid id, ObtenerCatalogoCredencialPorIdManejador manejador) =>
            {
                var resultado = await manejador.EjecutarAsync(id);
                return Results.Ok(resultado);
            })
            .WithName("ObtenerCatalogoCredencialPorId")
            .WithSummary("Obtiene una credencial de integración externa por su Id.")
            .Produces<ObtenerCatalogoCredencialPorIdRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
