using FluentValidation;
using Equisigner.Features.Firmas.Solicitud.Crear.Infraestructura;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Varios.HtmlToPdf;

/// <summary>
/// Convierte HTML a PDF, expuesto como endpoint publico independiente
/// para consumidores que necesiten convertir HTML a PDF sin pasar por el flujo de creacion de
/// solicitud. Reutiliza el mismo cliente Gotenberg ya usado en CrearSolicitudManejador.
/// </summary>
public class HtmlToPdfManejador(
    IHtmlToPdfClient htmlToPdfClient,
    IValidator<HtmlToPdfSolicitudDto> validador)
{
    public async Task<HtmlToPdfRespuestaDto> EjecutarAsync(HtmlToPdfSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultado = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var pdfBase64 = await htmlToPdfClient.ConvertirAsync(solicitud.Html, cancellationToken);

        return new HtmlToPdfRespuestaDto
        {
            ArchivoBase64 = pdfBase64
        };
    }
}
