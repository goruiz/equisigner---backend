using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.RechazarSolicitud;

public class RechazarSolicitudValidador : AbstractValidator<RechazarSolicitudSolicitudDto>
{
    public RechazarSolicitudValidador()
    {
        RuleFor(x => x.Guid)
            .NotEmpty()
            .WithMessage("El campo Guid es obligatorio.");

        RuleFor(x => x)
            .Must(x => x.Entidad.HasValue || x.EntidadId.HasValue || x.EntidadGuid.HasValue)
            .WithMessage("Debe proporcionar Entidad, EntidadId o EntidadGuid.");

        RuleFor(x => x.Entidad)
            .GreaterThan(0).When(x => x.Entidad.HasValue)
            .WithMessage("El campo Entidad debe ser mayor que cero.");

        RuleFor(x => x.EntidadId)
            .GreaterThan(0).When(x => x.EntidadId.HasValue)
            .WithMessage("El campo EntidadId debe ser mayor que cero.");

        RuleFor(x => x.EntidadGuid)
            .NotEqual(Guid.Empty).When(x => x.EntidadGuid.HasValue)
            .WithMessage("El campo EntidadGuid debe ser valido.");

        RuleFor(x => x.SubEntidadId)
            .GreaterThanOrEqualTo(0).When(x => x.SubEntidadId.HasValue)
            .WithMessage("El campo SubEntidadId no puede ser negativo.");

        RuleFor(x => x.Identificacion)
            .NotEmpty()
            .WithMessage("El campo Identificacion es obligatorio.")
            .MaximumLength(20)
            .WithMessage("El campo Identificacion no puede superar 20 caracteres.");

        RuleFor(x => x.Celular)
            .NotEmpty()
            .WithMessage("El campo Celular es obligatorio.")
            .MaximumLength(20)
            .WithMessage("El campo Celular no puede superar 20 caracteres.");

        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("El campo Email es obligatorio.")
            .EmailAddress()
            .WithMessage("El campo Email no tiene un formato valido.")
            .MaximumLength(200)
            .WithMessage("El campo Email no puede superar 200 caracteres.");

        RuleFor(x => x.MotivoRechazo)
            .NotEmpty()
            .WithMessage("El campo MotivoRechazo es obligatorio.")
            .MaximumLength(300)
            .WithMessage("El campo MotivoRechazo no puede superar 300 caracteres.");
    }
}
