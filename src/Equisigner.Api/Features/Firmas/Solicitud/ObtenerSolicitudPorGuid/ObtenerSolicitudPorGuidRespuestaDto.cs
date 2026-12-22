using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;

namespace Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

/// <summary>Detalle completo de una solicitud de firma: sus datos con estado y entidad, y sus documentos con contenido Base64.</summary>
public class ObtenerSolicitudPorGuidRespuestaDto
{
    public required BuscarSolicitudUnicaSinDocumentoRespuestaDto Solicitud { get; set; }
    public required List<SolicitudDocumentoDetalleDto> Documentos { get; set; }
}

/// <summary>
/// Documento de una solicitud. Se nombra con el prefijo "Solicitud" para evitar colisiones de schemaId en Swagger
/// con otros DTO llamados <c>DocumentoDetalleDto</c>.
/// </summary>
public class SolicitudDocumentoDetalleDto
{
    public required Guid Id { get; set; }
    public string? Nombre { get; set; }
    public string? Extension { get; set; }
    public string? Tipo { get; set; }
    public string? Base64 { get; set; }
}
