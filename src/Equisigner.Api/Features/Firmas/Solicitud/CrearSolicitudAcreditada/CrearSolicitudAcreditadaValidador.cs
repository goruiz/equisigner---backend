using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudAcreditada;

public class CrearSolicitudAcreditadaValidador : AbstractValidator<CrearSolicitudAcreditadaSolicitudDto>
{
    public CrearSolicitudAcreditadaValidador()
    {
        RuleFor(x => x.EntidadId)
            .GreaterThan(0)
            .WithMessage("El campo EntidadId es obligatorio.");

        RuleFor(x => x.Identificacion)
            .NotEmpty()
            .WithMessage("El campo Identificacion es obligatorio.")
            .MaximumLength(20)
            .WithMessage("El campo Identificacion no puede superar 20 caracteres.");

        RuleFor(x => x.Celular)
            .NotEmpty()
            .WithMessage("El campo Celular es obligatorio.")
            .Length(10)
            .WithMessage("El campo Celular debe tener 10 digitos.");

        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("El campo Email es obligatorio.")
            .EmailAddress()
            .WithMessage("El campo Email no tiene un formato valido.")
            .MaximumLength(200)
            .WithMessage("El campo Email no puede superar 200 caracteres.");

        RuleFor(x => x.Archivo)
            .NotNull()
            .WithMessage("El campo Archivo es obligatorio: la firma certificada requiere exactamente un unico documento.");
    }
}
