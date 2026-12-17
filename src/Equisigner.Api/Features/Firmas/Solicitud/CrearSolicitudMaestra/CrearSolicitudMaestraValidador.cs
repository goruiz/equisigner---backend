using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMaestra;

public class CrearSolicitudMaestraValidador : AbstractValidator<CrearSolicitudMaestraSolicitudDto>
{
    public CrearSolicitudMaestraValidador()
    {
        RuleFor(x => x)
            .Must(x => x.EntidadId > 0 || (x.EntidadGuid.HasValue && x.EntidadGuid.Value != Guid.Empty))
            .WithMessage("El campo Entidad es obligatorio.");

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

        RuleFor(x => x.Archivos)
            .Must(archivos => archivos.Count <= 10)
            .WithMessage("La cantidad de archivos supera el maximo permitido (10 archivos).");
    }
}
