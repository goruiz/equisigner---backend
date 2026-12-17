using FluentValidation;
using Microsoft.Extensions.Options;
using PdfSharp.Pdf.IO;
using Equisigner.Features.Firmas.Solicitud.WebhookConfirmacionFirma;
using System.Text.RegularExpressions;

namespace Equisigner.Features.Firmas.Solicitud.Crear;

public class CrearSolicitudValidador : AbstractValidator<CrearSolicitudSolicitudDto>
{
    public CrearSolicitudValidador(IOptions<WebhookConfirmacionFirmaOpciones> opcionesWebhook)
    {
        RuleFor(x => x.Entidad)
            .GreaterThan(0)
            .When(x => !x.EntidadGuid.HasValue)
            .WithMessage("El campo Entidad es obligatorio.");

        RuleFor(x => x.SubEntidad)
            .GreaterThan(0)
            .When(x => x.SubEntidad.HasValue)
            .WithMessage("El campo SubEntidad debe ser un identificador valido.");

        RuleFor(x => x.Identificacion)
            .NotEmpty()
            .WithMessage("El campo Identificacion es obligatorio.")
            .MaximumLength(20)
            .WithMessage("El campo Identificacion no puede superar 20 caracteres.");

        RuleFor(x => x.Celular)
            .NotEmpty()
            .WithMessage("El campo Celular es obligatorio.")
            .MaximumLength(20)
            .WithMessage("El campo Celular no puede superar 20 caracteres.");

        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("El campo Email es obligatorio.")
            .EmailAddress()
            .WithMessage("El campo Email no tiene un formato valido.")
            .MaximumLength(200)
            .WithMessage("El campo Email no puede superar 200 caracteres.");

        RuleFor(x => x)
            .Must(solicitud => solicitud.Archivo is { Count: > 0 }
                || !string.IsNullOrWhiteSpace(solicitud.ArchivoFormulario))
            .WithMessage("Debe enviar al menos un archivo valido (Archivo o ArchivoFormulario).");

        RuleFor(x => x.Archivo)
            .Must(archivos => archivos is null || archivos.Count <= 10)
            .WithMessage("La cantidad de archivos supera el maximo permitido (10 archivos).");

        RuleForEach(x => x.Archivo)
            .Cascade(CascadeMode.Stop)
            .Must(archivo => archivo is { Length: > 0 })
            .WithMessage("El campo Archivo es obligatorio.")
            .Must(archivo => archivo.Length <= 20 * 1024 * 1024)
            .WithMessage("El archivo no puede superar 20 MB.")
            .Must(EsPdfValido)
            .WithMessage("El archivo enviado no es un PDF valido o su estructura esta corrupta.")
            .When(solicitud => solicitud.Archivo is not null);

        RuleFor(x => x.ArchivoFormulario)
            .Must(html => Regex.IsMatch(html.Trim(), @"<\s*\w+[^>]*>")
                && (Regex.IsMatch(html.Trim(), @"<\s*html[\s>]", RegexOptions.IgnoreCase)
                    || Regex.IsMatch(html.Trim(), @"<\s*body[\s>]", RegexOptions.IgnoreCase)))
            .WithMessage("Archivo de formulario no valido: no contiene una estructura HTML valida.")
            .When(solicitud => !string.IsNullOrWhiteSpace(solicitud.ArchivoFormulario));

        // Webhook opcional (Smart Insurance Hub): sin el objeto, la solicitud se valida como siempre.
        RuleFor(x => x.WebhookConfirmacionFirma!)
            .SetValidator(new WebhookConfirmacionFirmaValidador(opcionesWebhook))
            .When(x => x.WebhookConfirmacionFirma is not null);
    }

    /// <summary>Comprueba que PDFsharp pueda leer la estructura del documento.</summary>
    internal static bool EsPdfValido(byte[] archivo)
    {
        if (archivo is not { Length: > 0 })
            return false;

        try
        {
            using var contenido = new MemoryStream(archivo);
            using var documento = PdfReader.Open(contenido, PdfDocumentOpenMode.Import);
            return true;
        }
        catch (Exception excepcion) when (excepcion is PdfReaderException
            or ArgumentException or InvalidOperationException or IOException)
        {
            return false;
        }
    }
}
