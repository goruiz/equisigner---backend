namespace Equisigner.Features.Firmas.Certificado.ObtenerCertificadoPorId;

public static class ObtenerCertificadoPorIdPuntoEntrada
{
    /// <summary>GET /api/equisigner/certificado/{id} - Obtiene un certificado digital por su Id, incluyendo el binario del archivo.</summary>
    public static RouteGroupBuilder MapObtenerCertificadoPorIdPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/{id:guid}", async (Guid id, ObtenerCertificadoPorIdManejador manejador) =>
            {
                var resultado = await manejador.EjecutarAsync(id);
                return Results.Ok(resultado);
            })
            .WithName("ObtenerCertificadoPorId")
            .WithSummary("Obtiene un certificado digital por su Id.")
            .Produces<ObtenerCertificadoPorIdRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
