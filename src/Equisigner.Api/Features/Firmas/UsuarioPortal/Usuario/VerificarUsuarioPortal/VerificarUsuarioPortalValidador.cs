using FluentValidation;

namespace Equisigner.Features.Firmas.UsuarioPortal.Usuario.VerificarUsuarioPortal;

public class VerificarUsuarioPortalValidador : AbstractValidator<VerificarUsuarioPortalSolicitudDto>
{
    public VerificarUsuarioPortalValidador()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("El campo Email es obligatorio.")
            .EmailAddress()
            .WithMessage("El campo Email no tiene un formato valido.")
            .MaximumLength(200)
            .WithMessage("El campo Email no puede superar 200 caracteres.");
    }
}
