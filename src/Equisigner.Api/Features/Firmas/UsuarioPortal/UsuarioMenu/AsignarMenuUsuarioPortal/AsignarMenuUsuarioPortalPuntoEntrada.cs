namespace Equisigner.Features.Firmas.UsuarioPortal.UsuarioMenu.AsignarMenuUsuarioPortal;

public static class AsignarMenuUsuarioPortalPuntoEntrada
{
    /// <summary>POST /api/equisigner/usuario-portal/{id}/menu — Asigna una opcion de menu a un usuario del portal.</summary>
    public static RouteGroupBuilder MapAsignarMenuUsuarioPortalPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/{id:guid}/menu", async (Guid id, AsignarMenuUsuarioPortalSolicitudDto solicitud, AsignarMenuUsuarioPortalManejador manejador) =>
            {
                if (id != solicitud.UsuarioPortalId)
                    return Results.BadRequest("El id de la ruta no coincide con el UsuarioPortalId de la solicitud.");

                var resultado = await manejador.EjecutarAsync(solicitud);
                return Results.Created($"/api/equisigner/usuario-portal/{id}/menu/{resultado.Id}", resultado);
            })
            .WithName("AsignarMenuUsuarioPortal")
            .WithSummary("Asigna una opcion de menu a un usuario del portal.")
            .Produces<AsignarMenuUsuarioPortalRespuestaDto>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
