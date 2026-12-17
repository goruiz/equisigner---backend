namespace Equisigner.Features.Firmas.Certificado.ObtenerTodosCertificados;

public static class ObtenerTodosCertificadosPuntoEntrada
{
    /// <summary>GET /api/equisigner/certificado - Lista todos los certificados digitales no eliminados.</summary>
    public static RouteGroupBuilder MapObtenerTodosCertificadosPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", async (ObtenerTodosCertificadosManejador manejador) =>
            {
                var resultado = await manejador.EjecutarAsync();
                return Results.Ok(resultado);
            })
            .WithName("ObtenerTodosCertificados")
            .WithSummary("Lista todos los certificados digitales no eliminados.")
            .Produces<List<ObtenerTodosCertificadosRespuestaDto>>(StatusCodes.Status200OK);

        return grupo;
    }
}
