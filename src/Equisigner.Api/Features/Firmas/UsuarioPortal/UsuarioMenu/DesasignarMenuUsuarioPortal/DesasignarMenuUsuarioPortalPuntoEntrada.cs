namespace Equisigner.Features.Firmas.UsuarioPortal.UsuarioMenu.DesasignarMenuUsuarioPortal;

public static class DesasignarMenuUsuarioPortalPuntoEntrada
{
    /// <summary>DELETE /api/equisigner/usuario-portal/menu/{id} — Desasigna (borrado logico) una opcion de menu de un usuario del portal.</summary>
    public static RouteGroupBuilder MapDesasignarMenuUsuarioPortalPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapDelete("/menu/{id:guid}", async (Guid id, DesasignarMenuUsuarioPortalManejador manejador) =>
            Results.Ok(await manejador.EjecutarAsync(id)))
            .WithName("DesasignarMenuUsuarioPortal")
            .WithSummary("Desasigna (borrado logico) una opcion de menu de un usuario del portal.")
            .Produces<DesasignarMenuUsuarioPortalRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
