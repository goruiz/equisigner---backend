namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitudDetalle;

/// <summary>Detalle de solicitud (firmante) firmado.</summary>
public class FirmarSolicitudDetalleRespuestaDto
{
    public Guid Id { get; set; }
    public Guid? SolicitudId { get; set; }
    public Guid? EstadoId { get; set; }
    public Guid IdDependiente { get; set; }
    public string? Identificacion { get; set; }
    public string? Email { get; set; }
    public string? Celular { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? DescripcionIngresoGestorDocumental { get; set; }
    public string? SignUuid { get; set; }
    public string? DocId { get; set; }
    public int? SolicitudValida { get; set; }
    public int? Orden { get; set; }
}
