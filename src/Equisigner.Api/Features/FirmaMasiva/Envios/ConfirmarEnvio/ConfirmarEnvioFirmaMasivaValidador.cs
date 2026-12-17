using FluentValidation;

namespace Equisigner.Features.FirmaMasiva.Envios.ConfirmarEnvio;

/// <summary>
/// Valida los campos del formulario. El Excel se valida al volver a ejecutar la validación de carga.
/// </summary>
public sealed class ConfirmarEnvioFirmaMasivaValidador : AbstractValidator<ConfirmarEnvioFirmaMasivaSolicitudDto>
{
    public ConfirmarEnvioFirmaMasivaValidador()
    {
        RuleFor(x => x.EntidadId)
            .NotEqual(Guid.Empty)
            .WithMessage("El tipo de documento es obligatorio");

        RuleFor(x => x.Descripcion)
            .NotEmpty()
            .WithMessage("La descripción es obligatoria");

        RuleFor(x => x.Descripcion)
            .Must(descripcion => descripcion!.Trim().Length <= 100)
            .When(x => !string.IsNullOrWhiteSpace(x.Descripcion))
            .WithMessage("La descripción no puede superar 100 caracteres");

        RuleFor(x => x.ClaveIdempotencia)
            .NotEqual(Guid.Empty)
            .WithMessage("La clave de idempotencia es obligatoria");

        RuleFor(x => x.ListosEsperados)
            .GreaterThanOrEqualTo(0)
            .WithMessage("La cantidad de documentos listos esperados no puede ser negativa");
    }
}
