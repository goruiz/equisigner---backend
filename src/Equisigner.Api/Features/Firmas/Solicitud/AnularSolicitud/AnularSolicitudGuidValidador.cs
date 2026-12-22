using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.AnularSolicitud;

public class AnularSolicitudGuidValidador : AbstractValidator<AnularSolicitudGuidSolicitudDto>
{
    public AnularSolicitudGuidValidador()
    {
        RuleFor(x => x.SolicitudId)
            .NotEmpty()
            .WithMessage("El campo SolicitudId es obligatorio.");
    }
}
