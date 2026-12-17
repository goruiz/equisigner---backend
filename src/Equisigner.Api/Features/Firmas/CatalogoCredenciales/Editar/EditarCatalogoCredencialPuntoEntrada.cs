namespace Equisigner.Features.Firmas.CatalogoCredenciales.Editar;

public static class EditarCatalogoCredencialPuntoEntrada
{
    /// <summary>PUT /api/equisigner/catalogo-credencial/{id} - Edita una credencial de integración externa existente.</summary>
    public static RouteGroupBuilder MapEditarCatalogoCredencialPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPut("/{id:guid}", async (Guid id, EditarCatalogoCredencialSolicitudDto solicitud, EditarCatalogoCredencialManejador manejador) =>
            {
                var resultado = await manejador.EjecutarAsync(id, solicitud);
                return Results.Ok(resultado);
            })
            .WithName("EditarCatalogoCredencial")
            .WithSummary("Edita una credencial de integración externa existente.")
            .Produces<EditarCatalogoCredencialRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
