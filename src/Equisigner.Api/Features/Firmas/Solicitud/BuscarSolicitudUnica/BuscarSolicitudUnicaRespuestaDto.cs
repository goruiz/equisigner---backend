using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;

namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnica;

/// <summary>Solicitud vigente de un <c>IdDependiente</c> junto con sus documentos activos (PDF en Base64).</summary>
public class BuscarSolicitudUnicaRespuestaDto
{
    public BuscarSolicitudUnicaSinDocumentoRespuestaDto Solicitud { get; set; } = new();
    public List<string> Documentos { get; set; } = [];
}
