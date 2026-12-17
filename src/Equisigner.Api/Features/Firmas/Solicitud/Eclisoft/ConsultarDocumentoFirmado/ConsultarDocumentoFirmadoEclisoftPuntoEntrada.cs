namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.ConsultarDocumentoFirmado;

public static class ConsultarDocumentoFirmadoEclisoftPuntoEntrada
{
    /// <summary>POST /api/equisigner/eclisoft/consultar-documento-firmado — Consulta los documentos firmados en ECLISOFT.</summary>
    public static RouteGroupBuilder MapConsultarDocumentoFirmadoEclisoftPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/consultar-documento-firmado", async (ConsultarDocumentoFirmadoEclisoftSolicitudDto solicitud, ConsultarDocumentoFirmadoEclisoftManejador manejador, CancellationToken cancellationToken) =>
            Results.Ok(await manejador.EjecutarAsync(solicitud, cancellationToken)))
            .WithName("ConsultarDocumentoFirmadoEclisoft")
            .WithSummary("Consulta los documentos firmados en ECLISOFT para la lista de ids indicada.")
            .Produces<ConsultarDocumentoFirmadoEclisoftRespuestaDto>()
            .Produces(StatusCodes.Status400BadRequest);

        return grupo;
    }
}
