namespace Equisigner.Features.Firmas.Solicitud.Documento.ObtenerDocumentosPorSolicitud;

/// <summary>Representa un documento (metadatos, sin el binario) asociado a una Solicitud, equivalente al legacy "Gestion/Documento/Descargar".</summary>
public class ObtenerDocumentosPorSolicitudRespuestaDto
{
    public required Guid Id { get; set; }
    public Guid? SolicitudId { get; set; }
    public Guid? SolicitudDetalleId { get; set; }
    public required string Nombre { get; set; }
    public required string Extension { get; set; }
    public required string Tipo { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
}
