using FluentValidation;

namespace Equisigner.Features.Gestion.Grupos;

public class GrupoEntidadValidador : AbstractValidator<GrupoEntidadSolicitudDto>
{
    public GrupoEntidadValidador()
    {
        RuleFor(x => x.GrupoId).GreaterThan(0).WithMessage("El campo grupoId es obligatorio.");
        RuleFor(x => x.EntidadId).GreaterThan(0).WithMessage("El campo entidadId es obligatorio.");
    }
}

public class GrupoUsuarioValidador : AbstractValidator<GrupoUsuarioSolicitudDto>
{
    public GrupoUsuarioValidador()
    {
        RuleFor(x => x.GrupoId).GreaterThan(0).WithMessage("El campo grupoId es obligatorio.");
        RuleFor(x => x.EntidadUsuarioId).GreaterThan(0).WithMessage("El campo entidadUsuarioId es obligatorio.");
    }
}
