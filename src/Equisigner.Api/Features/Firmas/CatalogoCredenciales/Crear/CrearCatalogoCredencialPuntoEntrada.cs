namespace Equisigner.Features.Firmas.CatalogoCredenciales.Crear;

public static class CrearCatalogoCredencialPuntoEntrada
{
    /// <summary>POST /api/equisigner/catalogo-credencial - Crea una nueva credencial de integración externa.</summary>
    public static RouteGroupBuilder MapCrearCatalogoCredencialPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/", async (CrearCatalogoCredencialSolicitudDto solicitud, CrearCatalogoCredencialManejador manejador) =>
            {
                var resultado = await manejador.EjecutarAsync(solicitud);
                return Results.Created($"/api/equisigner/catalogo-credencial/{resultado.Id}", resultado);
            })
            .WithName("CrearCatalogoCredencial")
            .WithSummary("Crea una nueva credencial de integración externa.")
            .Produces<CrearCatalogoCredencialRespuestaDto>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
