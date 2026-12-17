using FluentValidation;

namespace Equisigner.Features.Gestion.UsuariosEntidad.CrearUsuarioEntidad;

public class CrearUsuarioEntidadValidador : AbstractValidator<CrearUsuarioEntidadSolicitudDto>
{
    public CrearUsuarioEntidadValidador()
    {
        RuleFor(x => x.Nombres).NotEmpty().WithMessage("El campo Nombres es obligatorio.")
            .MaximumLength(200).WithMessage("El campo Nombres no puede superar 200 caracteres.");
        RuleFor(x => x.Apellidos).NotEmpty().WithMessage("El campo Apellidos es obligatorio.")
            .MaximumLength(200).WithMessage("El campo Apellidos no puede superar 200 caracteres.");
        RuleFor(x => x.Email).NotEmpty().WithMessage("El campo Email es obligatorio.")
            .MaximumLength(200).WithMessage("El campo Email no puede superar 200 caracteres.")
            .EmailAddress().WithMessage("El campo Email no es una dirección de correo válida.");
        RuleFor(x => x.PermisoVisualizacionId).GreaterThan(0).WithMessage("El campo PermisoVisualizacionId es obligatorio.");
    }
}
