using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.RechazarSolicitud;

public class RechazarSolicitudValidador : AbstractValidator<RechazarSolicitudSolicitudDto>
{
    public RechazarSolicitudValidador()
    {
        RuleFor(x => x.SolicitudId)
            .NotEmpty()
            .WithMessage("El campo SolicitudId es obligatorio.");

        RuleFor(x => x.EntidadId)
            .NotEmpty()
            .WithMessage("El campo EntidadId es obligatorio.");

        RuleFor(x => x.SubEntidadId)
            .NotEqual(Guid.Empty).When(x => x.SubEntidadId.HasValue)
            .WithMessage("El campo SubEntidadId debe ser un identificador valido.");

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
