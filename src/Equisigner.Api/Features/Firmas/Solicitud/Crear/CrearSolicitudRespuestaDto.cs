namespace Equisigner.Features.Firmas.Solicitud.Crear;

/// <summary>
/// Resultado interno de la generacion de una solicitud de firma electronica.
/// Los identificadores de catalogo usan Guid; el endpoint individual los adapta al contrato legacy.
/// Este DTO tambien se utiliza en los flujos masivos.
/// </summary>
public class CrearSolicitudRespuestaDto
{
    public required Guid Id { get; set; }
    public Guid EstadoId { get; set; }
    public Guid EntidadId { get; set; }
    public Guid? SubEntidadId { get; set; }
    public Guid? TipoId { get; set; }
    public string? Usuario { get; set; }
    public Guid IdDependiente { get; set; }
    public string? Codigo { get; set; }
    public required string Identificacion { get; set; }
    public string? Celular { get; set; }
    public string? Email { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? DescripcionIngresoGestorDocumental { get; set; }
    public required string SignUuid { get; set; }
    public required string DocId { get; set; }
    public string? UrlFirma { get; set; }
    public string? MotivoRechazo { get; set; }
    public int? SolicitudValida { get; set; }
    public string? EmailNotificantes { get; set; }
    public int? Pagina { get; set; }
    public int? FirmarP12 { get; set; }
    public string? FirmanteFirmarP12 { get; set; }
}
