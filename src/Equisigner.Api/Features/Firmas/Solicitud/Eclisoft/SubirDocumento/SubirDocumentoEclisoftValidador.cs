using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.SubirDocumento;

public class SubirDocumentoEclisoftValidador : AbstractValidator<SubirDocumentoEclisoftSolicitudDto>
{
    public SubirDocumentoEclisoftValidador()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("El campo Token es obligatorio.");
        RuleFor(x => x.SignUuid).NotEmpty().WithMessage("El campo SignUuid es obligatorio.");
        RuleFor(x => x.NombreArchivo).NotEmpty().WithMessage("El campo NombreArchivo es obligatorio.");
        RuleFor(x => x.Contenido).NotEmpty().WithMessage("El campo Contenido es obligatorio.");
    }
}
