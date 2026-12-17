using FluentValidation;

namespace Equisigner.Features.Firmas.UsuarioPortal.UsuarioMenu.AsignarMenuUsuarioPortal;

public class AsignarMenuUsuarioPortalValidador : AbstractValidator<AsignarMenuUsuarioPortalSolicitudDto>
{
    public AsignarMenuUsuarioPortalValidador()
    {
        RuleFor(x => x.UsuarioPortalId).NotEmpty().WithMessage("El campo UsuarioPortalId es obligatorio.");
        RuleFor(x => x.MenuId).NotEmpty().WithMessage("El campo MenuId es obligatorio.");
    }
}
