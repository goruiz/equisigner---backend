using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;
namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnica;

/// <summary>
/// Contenido de <c>datos</c> compatible con el legacy <c>Gestion/Solicitud/Buscar/Unico/Guid</c>
/// (<c>Solicitud.BuscarIdUnico</c>): la solicitud y <c>documentos</c> como lista de cadenas Base64
/// (el front accede a <c>datos.documentos[0]</c>).
/// </summary>
public class BuscarSolicitudUnicaDatosDto
{
    public Guid SolicitudId { get; set; }
    public BuscarSolicitudUnicaSinDocumentoSolicitudDto Solicitud { get; set; } = new();
    public List<string> Documentos { get; set; } = [];
}
