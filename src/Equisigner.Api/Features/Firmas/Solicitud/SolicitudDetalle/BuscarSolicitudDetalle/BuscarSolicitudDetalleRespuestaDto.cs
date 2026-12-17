namespace Equisigner.Features.Firmas.Solicitud.SolicitudDetalle.BuscarSolicitudDetalle;

/// <summary>Representa un firmante individual dentro de un listado filtrado por Solicitud.</summary>
public class BuscarSolicitudDetalleRespuestaDto
{
    public required Guid Id { get; set; }
    public Guid? EstadoId { get; set; }
    public string? EstadoDescripcion { get; set; }
    public int? Orden { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
}
