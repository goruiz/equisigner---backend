using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;

namespace Equisigner.Features.Firmas.Solicitud.SolicitudDetalle.ObtenerSolicitudDetallePorGuid;

/// <summary>Firmante de una solicitud masiva con su solicitud maestra y sus documentos.</summary>
public class ObtenerSolicitudDetallePorGuidRespuestaDto
{
    /// <summary>Solicitud padre (con su estado y entidad).</summary>
    public required BuscarSolicitudUnicaSinDocumentoRespuestaDto SolicitudMaestra { get; set; }

    /// <summary>Datos del firmante (SolicitudDetalle).</summary>
    public required SolicitudDetalleFirmanteDto Detalle { get; set; }

    public required List<DocumentoDetalleFirmanteDto> Documentos { get; set; }
}

/// <summary>Detalle de un firmante individual dentro de una solicitud de firma.</summary>
public class SolicitudDetalleFirmanteDto
{
    public required Guid Id { get; set; }
    public Guid? EstadoId { get; set; }
    public BuscarSolicitudUnicaSinDocumentoEstadoDto? Estado { get; set; }
    public string? Identificacion { get; set; }
    public string? Celular { get; set; }
    public string? Email { get; set; }
    public string? EmailNotificantes { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? SignUuid { get; set; }
    public string? DocId { get; set; }
    public string? UrlFirma { get; set; }
    public string? MotivoRechazo { get; set; }
    public int? SolicitudValida { get; set; }
    public string? Usuario { get; set; }
    public int? Orden { get; set; }
}

/// <summary>Documento del firmante.</summary>
public class DocumentoDetalleFirmanteDto
{
    public required Guid Id { get; set; }
    public Guid? SolicitudId { get; set; }
    public Guid? SolicitudDetalleId { get; set; }
    public string? Nombre { get; set; }
    public string? Extension { get; set; }
    public string? Tipo { get; set; }
    public string? Base64 { get; set; }
}
