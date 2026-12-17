using FluentValidation;

namespace Equisigner.Features.Firmas.CatalogoCredenciales.Editar;

public class EditarCatalogoCredencialValidador : AbstractValidator<EditarCatalogoCredencialSolicitudDto>
{
    public EditarCatalogoCredencialValidador()
    {
        RuleFor(x => x.Identificador)
            .NotEmpty()
            .WithMessage("El campo Identificador es obligatorio.")
            .MaximumLength(100)
            .WithMessage("El campo Identificador no puede superar 100 caracteres.");

        RuleFor(x => x.Usuario)
            .MaximumLength(200)
            .WithMessage("El campo Usuario no puede superar 200 caracteres.");

        RuleFor(x => x.Contrasena)
            .MaximumLength(200)
            .WithMessage("El campo Contrasena no puede superar 200 caracteres.");

        RuleFor(x => x.Otp)
            .MaximumLength(100)
            .WithMessage("El campo Otp no puede superar 100 caracteres.");

        RuleFor(x => x.Entorno)
            .MaximumLength(100)
            .WithMessage("El campo Entorno no puede superar 100 caracteres.");
    }
}
