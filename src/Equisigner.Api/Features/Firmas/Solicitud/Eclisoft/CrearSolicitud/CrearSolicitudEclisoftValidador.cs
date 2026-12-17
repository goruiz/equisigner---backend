using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.CrearSolicitud;

public class CrearSolicitudEclisoftValidador : AbstractValidator<CrearSolicitudEclisoftSolicitudDto>
{
    public CrearSolicitudEclisoftValidador()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("El campo Token es obligatorio.");
        RuleFor(x => x.Identificacion).NotEmpty().WithMessage("El campo Identificacion es obligatorio.");
    }
}
