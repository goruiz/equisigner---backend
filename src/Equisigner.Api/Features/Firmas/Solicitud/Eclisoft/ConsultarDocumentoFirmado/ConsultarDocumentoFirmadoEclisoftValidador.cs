using FluentValidation;

namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.ConsultarDocumentoFirmado;

public class ConsultarDocumentoFirmadoEclisoftValidador : AbstractValidator<ConsultarDocumentoFirmadoEclisoftSolicitudDto>
{
    public ConsultarDocumentoFirmadoEclisoftValidador()
    {
        RuleFor(x => x.Token).NotEmpty().WithMessage("El campo Token es obligatorio.");
        RuleFor(x => x.SignUuid).NotEmpty().WithMessage("El campo SignUuid es obligatorio.");
        RuleFor(x => x.IdsDocumentos).NotEmpty().WithMessage("Debe especificar al menos un id de documento.");
    }
}
