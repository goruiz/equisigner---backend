namespace Equisigner.Features.Firmas.UsuarioPortal.Usuario.ModificarUsuarioPortal;

public static class ModificarUsuarioPortalPuntoEntrada
{
    /// <summary>PUT /api/equisigner/usuario-portal/{id} — Modifica Nombre y Rol de un usuario del portal.</summary>
    public static RouteGroupBuilder MapModificarUsuarioPortalPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPut("/{id:guid}", async (Guid id, ModificarUsuarioPortalSolicitudDto solicitud, ModificarUsuarioPortalManejador manejador) =>
            {
                if (id != solicitud.UsuarioPortalId)
                    return Results.BadRequest("El id de la ruta no coincide con el UsuarioPortalId de la solicitud.");

                return Results.Ok(await manejador.EjecutarAsync(solicitud));
            })
            .WithName("ModificarUsuarioPortal")
            .WithSummary("Modifica Nombre y Rol de un usuario del portal existente.")
            .Produces<ModificarUsuarioPortalRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
