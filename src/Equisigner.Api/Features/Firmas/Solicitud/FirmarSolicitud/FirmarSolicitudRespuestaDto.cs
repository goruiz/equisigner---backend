namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud;

/// <summary>Solicitud firmada (la fila nueva en estado Firmado, o la ya existente si se repite la firma).</summary>
public class FirmarSolicitudRespuestaDto
{
    public required Guid Id { get; set; }
    public required Guid EstadoId { get; set; }
    public required Guid EntidadId { get; set; }
    public Guid? SubEntidadId { get; set; }
    public string? Codigo { get; set; }
    public required Guid IdDependiente { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }
    public string? Celular { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? DescripcionIngresoGestorDocumental { get; set; }
    public required string SignUuid { get; set; }
    public required string DocId { get; set; }
    public string? UrlFirma { get; set; }
    public string? MotivoRechazo { get; set; }
    public int? SolicitudValida { get; set; }
}
