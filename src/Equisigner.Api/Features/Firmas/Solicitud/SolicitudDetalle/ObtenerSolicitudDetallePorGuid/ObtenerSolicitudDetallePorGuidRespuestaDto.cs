using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

namespace Equisigner.Features.Firmas.Solicitud.SolicitudDetalle.ObtenerSolicitudDetallePorGuid;

/// <summary>
/// Estructura compatible con el legacy <c>SolicitudDetalle.BuscarGui(Guid)</c> (Modelos/SolicitudDetalle.cs),
/// consumida por el front para visualizar el documento del firmante: solicitud maestra, detalle y documentos.
/// </summary>
public class ObtenerSolicitudDetallePorGuidRespuestaDto
{
    public required Guid SolicitudId { get; set; }
    public required Guid SolicitudDetalleId { get; set; }

    /// <summary>Solicitud padre (con su Entidad).</summary>
    public required SolicitudDetalleDto SolicitudMaestra { get; set; }

    /// <summary>Datos del firmante (SolicitudDetalle).</summary>
    public required SolicitudDetalleFirmanteDto Solicitud { get; set; }

    public required List<DocumentoDetalleFirmanteDto> Documentos { get; set; }
}

/// <summary>Detalle de un firmante individual dentro de una solicitud de firma.</summary>
public class SolicitudDetalleFirmanteDto
{
    public required Guid Id { get; set; }
    public Guid? EstadoId { get; set; }
    public EstadoDetalleDto? Estado { get; set; }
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

/// <summary>Documento del firmante (equivalente a Entidades.Documento del legacy).</summary>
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
