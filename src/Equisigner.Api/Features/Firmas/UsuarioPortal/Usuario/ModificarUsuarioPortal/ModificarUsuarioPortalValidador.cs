using FluentValidation;

namespace Equisigner.Features.Firmas.UsuarioPortal.Usuario.ModificarUsuarioPortal;

public class ModificarUsuarioPortalValidador : AbstractValidator<ModificarUsuarioPortalSolicitudDto>
{
    public ModificarUsuarioPortalValidador()
    {
        RuleFor(x => x.UsuarioPortalId).NotEmpty().WithMessage("El campo UsuarioPortalId es obligatorio.");
        RuleFor(x => x.Nombre).NotEmpty().WithMessage("El campo Nombre es obligatorio.").MaximumLength(200);
        RuleFor(x => x.Rol).MaximumLength(500);
    }
}
