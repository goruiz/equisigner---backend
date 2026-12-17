using FluentValidation;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.ConsultarDocumentoFirmado;

/// <summary>
/// Equivalente al legacy <c>Firma.ConsultarDocumentoFirmado</c> (Modelos/Firma.cs), expuesto como
/// paso individual para que el front consulte los documentos firmados en ECLISOFT por separado.
/// </summary>
public class ConsultarDocumentoFirmadoEclisoftManejador(
    IEclisoftClient eclisoftClient,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IValidator<ConsultarDocumentoFirmadoEclisoftSolicitudDto> validador)
{
    private const string IdentificadorConsultarDocumentoFirmado = "ECLISOFTCONSULTARDOCUMENTOFIRMADO";

    public async Task<ConsultarDocumentoFirmadoEclisoftRespuestaDto> EjecutarAsync(ConsultarDocumentoFirmadoEclisoftSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultado = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorConsultarDocumentoFirmado, cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{IdentificadorConsultarDocumentoFirmado}' en el catalogo.");

        var documentos = await eclisoftClient.ConsultarDocumentoFirmadoAsync(
            credencial.Url ?? string.Empty,
            solicitud.SignUuid,
            solicitud.Token,
            solicitud.IdsDocumentos,
            cancellationToken);

        return new ConsultarDocumentoFirmadoEclisoftRespuestaDto
        {
            Documentos = documentos
        };
    }
}
