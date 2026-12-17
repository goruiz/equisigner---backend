using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.AnularSolicitud;

public class AnularSolicitudValidador : AbstractValidator<AnularSolicitudSolicitudDto>
{
    public AnularSolicitudValidador()
    {
        RuleFor(x => x.Identificacion)
            .NotEmpty()
            .WithMessage("El campo Identificacion es obligatorio.")
            .MaximumLength(20)
            .WithMessage("El campo Identificacion no puede superar 20 caracteres.");

        RuleFor(x => x.EntidadId)
            .GreaterThan(0)
            .WithMessage("El campo EntidadId es obligatorio.");
    }
}
