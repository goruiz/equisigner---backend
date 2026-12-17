namespace Equisigner.Features.Firmas.UsuarioPortal.Usuario.CambiarEstadoUsuarioPortal;

public static class CambiarEstadoUsuarioPortalPuntoEntrada
{
    /// <summary>PATCH /api/equisigner/usuario-portal/{id}/estado — Alterna el estado Activo del usuario del portal.</summary>
    public static RouteGroupBuilder MapCambiarEstadoUsuarioPortalPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPatch("/{id:guid}/estado", async (Guid id, CambiarEstadoUsuarioPortalManejador manejador) =>
            Results.Ok(await manejador.EjecutarAsync(id)))
            .WithName("CambiarEstadoUsuarioPortal")
            .WithSummary("Alterna el estado Activo/Inactivo de un usuario del portal.")
            .Produces<CambiarEstadoUsuarioPortalRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
