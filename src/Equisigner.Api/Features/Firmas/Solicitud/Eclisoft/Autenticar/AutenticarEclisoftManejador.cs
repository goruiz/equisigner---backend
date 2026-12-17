using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.Autenticar;

/// <summary>
/// Equivalente al legacy <c>Firma.Autenticar</c> (Modelos/Firma.cs), expuesto como paso individual
/// para que el front pueda ejecutar la autenticacion ECLISOFT por separado.
/// </summary>
public class AutenticarEclisoftManejador(
    IEclisoftClient eclisoftClient,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService)
{
    private const string IdentificadorAutenticacion = "ECLISOFTAUTENTICACION";
    private const string IdentificadorAutenticacionOtp = "ECLISOFTAUTENTICACION(OTP)";

    public async Task<AutenticarEclisoftRespuestaDto> EjecutarAsync(AutenticarEclisoftSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var identificadorCredencial = solicitud.ConOtp ? IdentificadorAutenticacionOtp : IdentificadorAutenticacion;

        var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(identificadorCredencial, cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{identificadorCredencial}' en el catalogo.");

        var autenticacion = await eclisoftClient.AutenticarAsync(
            credencial.Url ?? string.Empty,
            credencial.Usuario ?? string.Empty,
            credencial.Contrasena ?? string.Empty,
            cancellationToken);

        return new AutenticarEclisoftRespuestaDto
        {
            Exitoso = autenticacion.Exitoso,
            IdToken = autenticacion.Datos?.IdToken,
            Otp = autenticacion.Datos?.Otp,
            Mensaje = autenticacion.Mensaje
        };
    }
}
