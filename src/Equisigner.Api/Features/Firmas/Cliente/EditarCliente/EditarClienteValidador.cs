using FluentValidation;

namespace Equisigner.Features.Firmas.Cliente.EditarCliente;

public class EditarClienteValidador : AbstractValidator<EditarClienteSolicitudDto>
{
    public EditarClienteValidador()
    {
        RuleFor(x => x.Identificacion)
            .NotEmpty()
            .WithMessage("El campo Identificacion es obligatorio.")
            .MaximumLength(20)
            .WithMessage("El campo Identificacion no puede superar 20 caracteres.");

        RuleFor(x => x.Nombres)
            .MaximumLength(200)
            .WithMessage("El campo Nombres no puede superar 200 caracteres.");

        RuleFor(x => x.ApellidoPaterno)
            .MaximumLength(200)
            .WithMessage("El campo ApellidoPaterno no puede superar 200 caracteres.");

        RuleFor(x => x.ApellidoMaterno)
            .MaximumLength(200)
            .WithMessage("El campo ApellidoMaterno no puede superar 200 caracteres.");

        RuleFor(x => x.Provincia)
            .MaximumLength(200)
            .WithMessage("El campo Provincia no puede superar 200 caracteres.");

        RuleFor(x => x.Ciudad)
            .MaximumLength(200)
            .WithMessage("El campo Ciudad no puede superar 200 caracteres.");

        RuleFor(x => x.Direccion)
            .MaximumLength(200)
            .WithMessage("El campo Direccion no puede superar 200 caracteres.");
    }
}
