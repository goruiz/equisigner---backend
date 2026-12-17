using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitudDetalle;

public class FirmarSolicitudDetalleValidador : AbstractValidator<FirmarSolicitudDetalleSolicitudDto>
{
    public FirmarSolicitudDetalleValidador()
    {
        RuleFor(x => x.Guid).NotEmpty().WithMessage("El campo Guid es obligatorio.");
        RuleFor(x => x.GuidMaestro).NotEmpty().WithMessage("El campo GuidMaestro es obligatorio.");
        RuleFor(x => x.Entidad).NotEmpty().WithMessage("El campo Entidad es obligatorio.");
        RuleFor(x => x.Identificacion).NotEmpty().WithMessage("El campo Identificacion es obligatorio.");
        RuleFor(x => x.Email).NotEmpty().WithMessage("El campo Email es obligatorio.");
        RuleFor(x => x.Orden)
            .Must(o => int.TryParse(o, out var n) && n >= 1 && n <= 27)
            .WithMessage("El campo Orden debe ser un numero entre 1 y 27.");
    }
}
