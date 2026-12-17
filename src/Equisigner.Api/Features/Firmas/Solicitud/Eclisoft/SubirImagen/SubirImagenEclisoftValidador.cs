using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.SubirImagen;

public class SubirImagenEclisoftValidador : AbstractValidator<SubirImagenEclisoftSolicitudDto>
{
    public SubirImagenEclisoftValidador()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("El campo Token es obligatorio.");
        RuleFor(x => x.SignUuid).NotEmpty().WithMessage("El campo SignUuid es obligatorio.");
    }
}
