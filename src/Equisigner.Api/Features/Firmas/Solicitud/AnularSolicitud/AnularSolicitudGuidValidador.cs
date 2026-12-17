using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.AnularSolicitud;

public class AnularSolicitudGuidValidador : AbstractValidator<AnularSolicitudGuidSolicitudDto>
{
    public AnularSolicitudGuidValidador()
    {
        RuleFor(x => x.Guid)
            .NotEmpty()
            .WithMessage("El campo Guid es obligatorio.");
    }
}
