using FluentValidation;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.CrearSolicitud;

/// <summary>
/// Equivalente al legacy <c>Firma.CrearSolicitud</c> (Modelos/Firma.cs), expuesto como paso
/// individual para que el front pueda crear la solicitud en ECLISOFT por separado.
/// </summary>
public class CrearSolicitudEclisoftManejador(
    IEclisoftClient eclisoftClient,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IValidator<CrearSolicitudEclisoftSolicitudDto> validador)
{
    private const string IdentificadorCrearSolicitud = "ECLISOFTCREARSOLICITUD";

    public async Task<CrearSolicitudEclisoftRespuestaDto> EjecutarAsync(CrearSolicitudEclisoftSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultado = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorCrearSolicitud, cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{IdentificadorCrearSolicitud}' en el catalogo.");

        var clienteEclisoft = new EclisoftClienteDto
        {
            Nombres = solicitud.Nombres,
            ApellidoPaterno = solicitud.ApellidoPaterno,
            ApellidoMaterno = solicitud.ApellidoMaterno,
            Provincia = solicitud.Provincia,
            Ciudad = solicitud.Ciudad,
            Direccion = solicitud.Direccion,
            Celular = solicitud.Celular,
            Identificacion = solicitud.Identificacion,
            Email = solicitud.Email
        };

        var crearSolicitud = await eclisoftClient.CrearSolicitudAsync(credencial.Url ?? string.Empty, solicitud.Token, clienteEclisoft, cancellationToken);

        return new CrearSolicitudEclisoftRespuestaDto
        {
            Exitoso = crearSolicitud.Exitoso,
            SolicitudId = crearSolicitud.Datos,
            Mensaje = crearSolicitud.Mensaje
        };
    }
}
