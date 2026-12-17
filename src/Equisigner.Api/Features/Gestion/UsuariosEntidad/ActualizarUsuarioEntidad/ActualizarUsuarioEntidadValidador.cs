using FluentValidation;

namespace Equisigner.Features.Gestion.UsuariosEntidad.ActualizarUsuarioEntidad;

public class ActualizarUsuarioEntidadValidador : AbstractValidator<ActualizarUsuarioEntidadSolicitudDto>
{
    public ActualizarUsuarioEntidadValidador()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("El campo Id es obligatorio.");

        // Los campos ausentes (null) no se validan: significan "sin cambio". Si vienen, no pueden quedar vacíos.
        RuleFor(x => x.Nombres).NotEmpty().WithMessage("El campo Nombres no puede quedar vacío.")
            .MaximumLength(200).WithMessage("El campo Nombres no puede superar 200 caracteres.")
            .When(x => x.Nombres is not null);
        RuleFor(x => x.Apellidos).NotEmpty().WithMessage("El campo Apellidos no puede quedar vacío.")
            .MaximumLength(200).WithMessage("El campo Apellidos no puede superar 200 caracteres.")
            .When(x => x.Apellidos is not null);
        RuleFor(x => x.Email).NotEmpty().WithMessage("El campo Email no puede quedar vacío.")
            .MaximumLength(200).WithMessage("El campo Email no puede superar 200 caracteres.")
            .EmailAddress().WithMessage("El campo Email no es una dirección de correo válida.")
            .When(x => x.Email is not null);
        RuleFor(x => x.PermisoVisualizacionId!.Value).GreaterThan(0).WithMessage("El campo PermisoVisualizacionId no es válido.")
            .When(x => x.PermisoVisualizacionId.HasValue);
    }
}
