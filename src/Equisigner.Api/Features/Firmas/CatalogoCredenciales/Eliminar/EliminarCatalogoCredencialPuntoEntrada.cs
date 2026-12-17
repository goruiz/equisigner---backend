namespace Equisigner.Features.Firmas.CatalogoCredenciales.Eliminar;

public static class EliminarCatalogoCredencialPuntoEntrada
{
    /// <summary>DELETE /api/equisigner/catalogo-credencial/{id} - Elimina (borrado lógico) una credencial de integración externa.</summary>
    public static RouteGroupBuilder MapEliminarCatalogoCredencialPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapDelete("/{id:guid}", async (Guid id, EliminarCatalogoCredencialManejador manejador) =>
            {
                var resultado = await manejador.EjecutarAsync(id);
                return Results.Ok(resultado);
            })
            .WithName("EliminarCatalogoCredencial")
            .WithSummary("Elimina (borrado lógico) una credencial de integración externa.")
            .Produces<EliminarCatalogoCredencialRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
