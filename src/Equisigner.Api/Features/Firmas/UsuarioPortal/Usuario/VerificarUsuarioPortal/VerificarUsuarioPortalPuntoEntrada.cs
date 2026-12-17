namespace Equisigner.Features.Firmas.UsuarioPortal.Usuario.VerificarUsuarioPortal;

public static class VerificarUsuarioPortalPuntoEntrada
{
    /// <summary>POST /api/equisigner/usuario-portal/verificar — Verifica o auto-provisiona un usuario del portal y retorna sus menus asignados.</summary>
    public static RouteGroupBuilder MapVerificarUsuarioPortalPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/verificar", async (VerificarUsuarioPortalSolicitudDto solicitud, VerificarUsuarioPortalManejador manejador) =>
            Results.Ok(await manejador.EjecutarAsync(solicitud)))
            .WithName("VerificarUsuarioPortal")
            .WithSummary("Verifica un usuario del portal por email; si no existe lo crea y le asigna el menu por defecto.")
            .Produces<VerificarUsuarioPortalRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
