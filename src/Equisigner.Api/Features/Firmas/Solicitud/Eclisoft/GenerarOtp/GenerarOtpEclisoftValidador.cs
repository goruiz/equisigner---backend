using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.GenerarOtp;

public class GenerarOtpEclisoftValidador : AbstractValidator<GenerarOtpEclisoftSolicitudDto>
{
    public GenerarOtpEclisoftValidador()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("El campo Token es obligatorio.");
        RuleFor(x => x.SignUuid).NotEmpty().WithMessage("El campo SignUuid es obligatorio.");
    }
}
