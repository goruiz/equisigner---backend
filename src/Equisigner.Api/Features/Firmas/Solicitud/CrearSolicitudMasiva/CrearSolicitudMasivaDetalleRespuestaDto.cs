namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMasiva;

/// <summary>Datos del SolicitudDetalle creado para un firmante del lote masivo.</summary>
public class CrearSolicitudMasivaDetalleRespuestaDto
{
    public Guid Id { get; set; }
    public Guid? SolicitudId { get; set; }
    public Guid? EstadoId { get; set; }
    public Guid IdDependiente { get; set; }
    public string? Identificacion { get; set; }
    public string? Celular { get; set; }
    public string? Email { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
    public string? UrlFirma { get; set; }
    public string? EmailNotificantes { get; set; }
    public int? Orden { get; set; }
    public string? Usuario { get; set; }
}
