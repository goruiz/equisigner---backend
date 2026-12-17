namespace Equisigner.Features.Firmas.Certificado.Editar;

public static class EditarCertificadoPuntoEntrada
{
    /// <summary>PUT /api/equisigner/certificado/{id} - Edita un certificado digital existente.</summary>
    public static RouteGroupBuilder MapEditarCertificadoPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPut("/{id:guid}", async (Guid id, EditarCertificadoSolicitudDto solicitud, EditarCertificadoManejador manejador) =>
            {
                var resultado = await manejador.EjecutarAsync(id, solicitud);
                return Results.Ok(resultado);
            })
            .WithName("EditarCertificado")
            .WithSummary("Edita un certificado digital existente.")
            .Produces<EditarCertificadoRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
