namespace Equisigner.Features.Firmas.UsuarioPortal.Usuario.ObtenerTodos;

public static class ObtenerTodosUsuariosPortalPuntoEntrada
{
    /// <summary>GET /api/equisigner/usuario-portal — Retorna el catalogo completo de usuarios del portal.</summary>
    public static RouteGroupBuilder MapObtenerTodosUsuariosPortalPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", async (ObtenerTodosUsuariosPortalManejador manejador) =>
            Results.Ok(await manejador.EjecutarAsync()))
            .WithName("ObtenerTodosUsuariosPortal")
            .WithSummary("Obtiene el catalogo completo de usuarios del portal administrativo (Equisigner).")
            .Produces<List<ObtenerTodosUsuariosPortalRespuestaDto>>();

        return grupo;
    }
}
