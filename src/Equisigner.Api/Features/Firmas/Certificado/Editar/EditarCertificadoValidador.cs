using FluentValidation;

namespace Equisigner.Features.Firmas.Certificado.Editar;

public class EditarCertificadoValidador : AbstractValidator<EditarCertificadoSolicitudDto>
{
    public EditarCertificadoValidador()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty()
            .WithMessage("El campo Nombre es obligatorio.")
            .MaximumLength(200)
            .WithMessage("El campo Nombre no puede superar 200 caracteres.");

        RuleFor(x => x.Clave)
            .NotEmpty()
            .WithMessage("El campo Clave es obligatorio.");

        RuleFor(x => x.Acronimo)
            .NotEmpty()
            .WithMessage("El campo Acronimo es obligatorio.")
            .MaximumLength(100)
            .WithMessage("El campo Acronimo no puede superar 100 caracteres.");

        RuleFor(x => x.Archivo)
            .NotEmpty()
            .WithMessage("El campo Archivo es obligatorio.");
    }
}
