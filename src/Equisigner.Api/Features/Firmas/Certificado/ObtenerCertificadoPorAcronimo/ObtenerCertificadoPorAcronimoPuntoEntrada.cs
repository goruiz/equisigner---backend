using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

namespace Equisigner.Features.Firmas.Certificado.ObtenerCertificadoPorAcronimo;

public static class ObtenerCertificadoPorAcronimoPuntoEntrada
{
    /// <summary>
    /// GET /api/equisigner/certificado/listar-by-acronimo?acronimo= - equivalente al legacy
    /// <c>Gestion/Certificado/ListarByAcronimo</c>. Responde siempre HTTP 200; el resultado logico viaja en <c>codigo</c>.
    /// </summary>
    public static RouteGroupBuilder MapObtenerCertificadoPorAcronimoPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/listar-by-acronimo", async (string acronimo, ObtenerCertificadoPorAcronimoManejador manejador, CancellationToken cancellationToken) =>
                Results.Ok(await manejador.EjecutarAsync(acronimo, cancellationToken)))
            .AllowAnonymous()
            .WithName("ObtenerCertificadoPorAcronimo")
            .WithSummary("Obtiene el certificado digital activo por acronimo (compatible con el legacy ListarByAcronimo).")
            .Produces<RespuestaEnvelopeDto<ObtenerCertificadoPorAcronimoRespuestaDto>>(StatusCodes.Status200OK);

        return grupo;
    }
}
