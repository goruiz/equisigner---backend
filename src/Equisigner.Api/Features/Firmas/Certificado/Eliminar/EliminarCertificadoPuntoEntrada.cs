namespace Equisigner.Features.Firmas.Certificado.Eliminar;

public static class EliminarCertificadoPuntoEntrada
{
    /// <summary>DELETE /api/equisigner/certificado/{id} - Elimina (borrado lógico) un certificado digital.</summary>
    public static RouteGroupBuilder MapEliminarCertificadoPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapDelete("/{id:guid}", async (Guid id, EliminarCertificadoManejador manejador) =>
            {
                var resultado = await manejador.EjecutarAsync(id);
                return Results.Ok(resultado);
            })
            .WithName("EliminarCertificado")
            .WithSummary("Elimina (borrado lógico) un certificado digital.")
            .Produces<EliminarCertificadoRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
