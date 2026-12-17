namespace Equisigner.Features.Firmas.Solicitud.AnularSolicitud;

/// <summary>
/// Contenido de <c>datos</c> compatible con el legacy <c>Gestion/Solicitud/Anular</c> y <c>Anular/Guid</c>
/// (<c>IRespuesta&lt;Solicitud&gt;</c>): la nueva solicitud con estado Cancelado, con los mismos nombres de
/// propiedad que la entidad legacy. Como en el legacy, <c>estado</c> y <c>entidad</c> no se cargan (null).
/// Los identificadores numericos de estado y entidad se exponen mediante <c>IdLegacy</c>.
/// </summary>
public class AnularSolicitudRespuestaDto
{
    public Guid Id { get; set; }
    public long EstadoId { get; set; }
    public object? Estado { get; set; }
    public long EntidadId { get; set; }
    public object? Entidad { get; set; }
    public long? SubEntidadId { get; set; } = 0;
    public long? TipoId { get; set; }
    public string? Usuario { get; set; }
    public Guid IdDependiente { get; set; }
    public string? Codigo { get; set; }
    public string? Identificacion { get; set; }
    public string? Celular { get; set; }
    public string? Email { get; set; }
    public string? EmailNotificantes { get; set; }
    public DateTime? FechaIngreso { get; set; }
    public DateTime? FechaVigencia { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? SignUuid { get; set; }
    public string? DocId { get; set; }
    public string? UrlFirma { get; set; }
    public string? MotivoRechazo { get; set; }
    public int? SolicitudValida { get; set; }
}
