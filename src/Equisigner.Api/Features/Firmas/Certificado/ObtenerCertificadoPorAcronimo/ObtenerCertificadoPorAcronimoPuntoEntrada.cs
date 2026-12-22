namespace Equisigner.Features.Firmas.Certificado.ObtenerCertificadoPorAcronimo;

public static class ObtenerCertificadoPorAcronimoPuntoEntrada
{
    /// <summary>GET /api/equisigner/certificado/por-acronimo?acronimo= - Certificado digital activo por acrónimo. Requiere autenticación (devuelve la clave del certificado).</summary>
    public static RouteGroupBuilder MapObtenerCertificadoPorAcronimoPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/por-acronimo", async (string acronimo, ObtenerCertificadoPorAcronimoManejador manejador, CancellationToken cancellationToken) =>
                Results.Ok(await manejador.EjecutarAsync(acronimo, cancellationToken)))
            .WithName("ObtenerCertificadoPorAcronimo")
            .WithSummary("Obtiene el certificado digital activo por acrónimo.")
            .Produces<ObtenerCertificadoPorAcronimoRespuestaDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return grupo;
    }
}
