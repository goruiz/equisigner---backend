using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;

namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.Firmar;

public class FirmarEclisoftSolicitudDto
{
    public required string Token { get; set; }
    public required string SignUuid { get; set; }
    public required string Otp { get; set; }
    public required List<EclisoftDocumentoFirmaDto> Documentos { get; set; }
}
