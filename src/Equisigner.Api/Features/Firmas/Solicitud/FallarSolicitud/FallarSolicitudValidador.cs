using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.FallarSolicitud;

public class FallarSolicitudValidador : AbstractValidator<FallarSolicitudSolicitudDto>
{
    public FallarSolicitudValidador()
    {
        RuleFor(x => x.SolicitudId)
            .NotEmpty()
            .WithMessage("El campo SolicitudId es obligatorio.");

        RuleFor(x => x.EntidadId)
            .NotEmpty()
            .WithMessage("El campo EntidadId es obligatorio.");

        RuleFor(x => x.Identificacion)
            .NotEmpty()
            .WithMessage("El campo Identificacion es obligatorio.")
            .MaximumLength(20)
            .WithMessage("El campo Identificacion no puede superar 20 caracteres.");

        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("El campo Email es obligatorio.");

        RuleFor(x => x.Celular)
            .NotEmpty()
            .WithMessage("El campo Celular es obligatorio.");
    }
}
