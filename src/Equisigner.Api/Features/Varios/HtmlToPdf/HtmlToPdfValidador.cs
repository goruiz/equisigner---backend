using FluentValidation;

namespace Equisigner.Features.Varios.HtmlToPdf;

public class HtmlToPdfValidador : AbstractValidator<HtmlToPdfSolicitudDto>
{
    public HtmlToPdfValidador()
    {
        RuleFor(x => x.Html).NotEmpty().WithMessage("El campo Html es obligatorio.");
    }
}
