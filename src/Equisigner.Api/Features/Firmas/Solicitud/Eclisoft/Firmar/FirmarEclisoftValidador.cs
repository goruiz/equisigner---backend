using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.Firmar;

public class FirmarEclisoftValidador : AbstractValidator<FirmarEclisoftSolicitudDto>
{
    public FirmarEclisoftValidador()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("El campo Token es obligatorio.");
        RuleFor(x => x.SignUuid).NotEmpty().WithMessage("El campo SignUuid es obligatorio.");
        RuleFor(x => x.Otp).NotEmpty().WithMessage("El campo Otp es obligatorio.");
        RuleFor(x => x.Documentos).NotEmpty().WithMessage("Debe especificar al menos un documento a firmar.");
    }
}
