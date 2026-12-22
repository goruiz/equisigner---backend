namespace Equisigner.Features.Firmas.Solicitud.Crear;

public static class CrearSolicitudPuntoEntrada
{
    /// <summary>POST /api/equisigner/solicitud - Genera una nueva solicitud de firma electronica.</summary>
    /// <remarks>
    /// Endpoint anonimo (AllowAnonymous): quienes firman son terceros ajenos a la empresa que no
    /// necesariamente cuentan con un mecanismo de autenticacion propio, por lo que no se exige
    /// el JWT que si requieren el resto de operaciones del grupo /api/equisigner/solicitud.
    /// Los errores de validacion o de negocio los traduce el middleware global (400/404).
    /// </remarks>
    public static RouteGroupBuilder MapCrearSolicitudPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/", async (CrearSolicitudSolicitudDto solicitud, CrearSolicitudManejador manejador) =>
            {
                var respuesta = await manejador.EjecutarAsync(solicitud);
                return Results.Created($"/api/equisigner/solicitud/{respuesta.Id}", respuesta);
            })
            .WithName("CrearSolicitud")
            .WithSummary("Genera una solicitud de firma y devuelve la solicitud creada.")
            .AllowAnonymous()
            .Produces<CrearSolicitudRespuestaDto>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
