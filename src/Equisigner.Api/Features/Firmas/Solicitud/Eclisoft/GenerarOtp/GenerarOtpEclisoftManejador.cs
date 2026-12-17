using FluentValidation;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.GenerarOtp;

/// <summary>
/// Equivalente al legacy <c>Firma.GenerarOTP</c> (Modelos/Firma.cs), expuesto como paso
/// individual para que el front solicite el OTP a ECLISOFT por separado.
/// </summary>
public class GenerarOtpEclisoftManejador(
    IEclisoftClient eclisoftClient,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IValidator<GenerarOtpEclisoftSolicitudDto> validador)
{
    private const string IdentificadorGenerarOtp = "ECLISOFTGENERAROTP";

    public async Task<GenerarOtpEclisoftRespuestaDto> EjecutarAsync(GenerarOtpEclisoftSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultado = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorGenerarOtp, cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{IdentificadorGenerarOtp}' en el catalogo.");

        var generacion = await eclisoftClient.GenerarOtpAsync(credencial.Url ?? string.Empty, solicitud.SignUuid, solicitud.Token, cancellationToken);

        return new GenerarOtpEclisoftRespuestaDto
        {
            Exitoso = generacion.Exitoso,
            Datos = generacion.Datos,
            Mensaje = generacion.Mensaje
        };
    }
}
