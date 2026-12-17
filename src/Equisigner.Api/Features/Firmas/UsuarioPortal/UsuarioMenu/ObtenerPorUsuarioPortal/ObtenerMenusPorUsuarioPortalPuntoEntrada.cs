namespace Equisigner.Features.Firmas.UsuarioPortal.UsuarioMenu.ObtenerPorUsuarioPortal;

public static class ObtenerMenusPorUsuarioPortalPuntoEntrada
{
    /// <summary>GET /api/equisigner/usuario-portal/{usuarioPortalId}/menu — Retorna los menus asignados a un usuario del portal.</summary>
    public static RouteGroupBuilder MapObtenerMenusPorUsuarioPortalPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/{usuarioPortalId:guid}/menu", async (Guid usuarioPortalId, ObtenerMenusPorUsuarioPortalManejador manejador) =>
            Results.Ok(await manejador.EjecutarAsync(usuarioPortalId)))
            .WithName("ObtenerMenusPorUsuarioPortal")
            .WithSummary("Obtiene los menus asignados a un usuario del portal administrativo (Equisigner).")
            .Produces<List<ObtenerMenusPorUsuarioPortalRespuestaDto>>();

        return grupo;
    }
}
