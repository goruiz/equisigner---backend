namespace Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

/// <summary>
/// Representa el detalle completo de una solicitud de firma, incluyendo su Estado, Entidad y Tipo.
/// Estructura anidada compatible con el legacy <c>Solicitud.BuscarGui(Guid)</c> (Modelos/Solicitud.cs),
/// consumida directamente por el front Angular legado (aceptacion/rechazo/firma components).
/// </summary>
public class ObtenerSolicitudPorGuidDatosDto
{
    public required Guid SolicitudId { get; set; }
    public required SolicitudDetalleDto Solicitud { get; set; }
    public required List<SolicitudDocumentoDetalleDto> Documentos { get; set; }
}

public class SolicitudDetalleDto
{
    public required Guid Id { get; set; }
    public required Guid EstadoId { get; set; }
    public EstadoDetalleDto? Estado { get; set; }
    public required Guid EntidadId { get; set; }
    public EntidadDetalleDto? Entidad { get; set; }
    public Guid? SubEntidadId { get; set; }
    public string? SubEntidadDescripcion { get; set; }
    public Guid? TipoId { get; set; }
    public string? TipoDescripcion { get; set; }
    public string? Usuario { get; set; }
    public Guid IdDependiente { get; set; }
    public string? Codigo { get; set; }
    public required string Identificacion { get; set; }
    public required string Celular { get; set; }
    public required string Email { get; set; }
    public string? EmailNotificantes { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? DescripcionIngresoGestorDocumental { get; set; }
    public required string SignUuid { get; set; }
    public required string DocId { get; set; }
    public string? UrlFirma { get; set; }
    public string? MotivoRechazo { get; set; }
    public int? SolicitudValida { get; set; }
    public int? Pagina { get; set; }
    public int? FirmarP12 { get; set; }
    public string? FirmanteFirmarP12 { get; set; }
}

public class EstadoDetalleDto
{
    public required Guid Id { get; set; }
    public string? Descripcion { get; set; }
}

/// <summary>
/// Nota: la propiedad <c>Descipcion</c> preserva intencionalmente el typo del legacy
/// (Entidades/Entidad.cs), ya que el front Angular (aceptacion/rechazo/firma.component.html)
/// hace binding literal a <c>entidad.descipcion</c>.
/// </summary>
public class EntidadDetalleDto
{
    public required Guid Id { get; set; }
    public string? Descipcion { get; set; }
    public int? Otp { get; set; }
}

/// <summary>
/// Nota: se nombra con el prefijo "Solicitud" para evitar colisiones de schemaId en Swagger
/// con otros DTO llamados <c>DocumentoDetalleDto</c> (Swashbuckle genera el
/// schemaId a partir del nombre corto de la clase, sin namespace).
/// </summary>
public class SolicitudDocumentoDetalleDto
{
    public required Guid Id { get; set; }
    public string? Nombre { get; set; }
    public string? Extension { get; set; }
    public string? Tipo { get; set; }
    public string? Base64 { get; set; }
}
