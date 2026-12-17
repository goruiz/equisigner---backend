namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudes;

/// <summary>Representa una solicitud de firma dentro de un listado de busqueda filtrada.</summary>
public class BuscarSolicitudesRespuestaDto
{
    public required Guid Id { get; set; }
    public required Guid EstadoId { get; set; }
    public string? EstadoDescripcion { get; set; }
    public required Guid EntidadId { get; set; }
    public string? EntidadDescripcion { get; set; }
    public Guid? TipoId { get; set; }
    public string? Usuario { get; set; }
    public string? Codigo { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
}
