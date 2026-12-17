using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud;

public class FirmarSolicitudValidador : AbstractValidator<FirmarSolicitudSolicitudDto>
{
    public FirmarSolicitudValidador()
    {
        RuleFor(x => x.Guid)
            .NotEmpty()
            .WithMessage("El campo Guid es obligatorio.");

        RuleFor(x => x.Entidad)
            .NotEmpty()
            .WithMessage("El campo Entidad es obligatorio.");

        RuleFor(x => x.Identificacion)
            .NotEmpty()
            .WithMessage("El campo Identificacion es obligatorio.");

        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("El campo Email es obligatorio.");
    }
}
