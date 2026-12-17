using FluentValidation;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.SubirDocumento;

/// <summary>
/// Equivalente al legacy <c>Firma.SubirDocumento</c> (Modelos/Firma.cs), expuesto como paso
/// individual para que el front pueda subir un documento a ECLISOFT por separado.
/// </summary>
public class SubirDocumentoEclisoftManejador(
    IEclisoftClient eclisoftClient,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IValidator<SubirDocumentoEclisoftSolicitudDto> validador)
{
    private const string IdentificadorSubirDocumento = "ECLISOFTSUBIRDOCUMENTO";

    public async Task<SubirDocumentoEclisoftRespuestaDto> EjecutarAsync(SubirDocumentoEclisoftSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultado = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var credencial = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorSubirDocumento, cancellationToken)
            ?? throw new ReglaNegocioException($"No se encontro la credencial '{IdentificadorSubirDocumento}' en el catalogo.");

        var subida = await eclisoftClient.SubirDocumentoAsync(
            credencial.Url ?? string.Empty,
            solicitud.SignUuid,
            solicitud.Token,
            solicitud.NombreArchivo,
            solicitud.Contenido,
            cancellationToken);

        return new SubirDocumentoEclisoftRespuestaDto
        {
            Exitoso = subida.Exitoso,
            Datos = subida.Datos,
            Mensaje = subida.Mensaje
        };
    }
}
