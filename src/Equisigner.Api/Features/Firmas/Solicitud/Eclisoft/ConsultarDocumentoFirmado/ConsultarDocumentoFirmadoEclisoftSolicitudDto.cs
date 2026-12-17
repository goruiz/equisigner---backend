namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.ConsultarDocumentoFirmado;

public class ConsultarDocumentoFirmadoEclisoftSolicitudDto
{
    public required string Token { get; set; }
    public required string SignUuid { get; set; }
    public required List<string> IdsDocumentos { get; set; }
}
