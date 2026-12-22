namespace Equisigner.Features.Firmas.Solicitud.AnularSolicitud;

/// <summary>Solicitud de anulacion creada: una nueva solicitud con estado Cancelado que apunta a la original.</summary>
public class AnularSolicitudRespuestaDto
{
    public Guid Id { get; set; }

    /// <summary>Solicitud que se anulo.</summary>
    public Guid SolicitudOriginalId { get; set; }
    public Guid EstadoId { get; set; }
    public Guid EntidadId { get; set; }
    public Guid? SubEntidadId { get; set; }
    public string? Codigo { get; set; }
    public string? Identificacion { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
}
