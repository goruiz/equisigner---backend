using FluentValidation;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.Firmar;

/// <summary>
/// Equivalente al legacy <c>Firma.FirmarDocumento</c> (Modelos/Firma.cs), expuesto como paso
/// individual para que el front ejecute la firma del documento en ECLISOFT por separado.
/// </summary>
public class FirmarEclisoftManejador(
    IEclisoftClient eclisoftClient,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IValidator<FirmarEclisoftSolicitudDto> validador)
{
    private const string IdentificadorFirmarDocumento = "ECLISOFTFIRMARDOCUMENTO";

    public async Task<FirmarEclisoftRespuestaDto> EjecutarAsync(FirmarEclisoftSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultado = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorFirmarDocumento, cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{IdentificadorFirmarDocumento}' en el catalogo.");

        var firma = await eclisoftClient.FirmarDocumentoAsync(
            credencial.Url ?? string.Empty,
            solicitud.SignUuid,
            solicitud.Token,
            solicitud.Otp,
            solicitud.Documentos,
            cancellationToken);

        return new FirmarEclisoftRespuestaDto
        {
            Exitoso = firma.Exitoso,
            Datos = firma.Datos,
            Mensaje = firma.Mensaje
        };
    }
}
