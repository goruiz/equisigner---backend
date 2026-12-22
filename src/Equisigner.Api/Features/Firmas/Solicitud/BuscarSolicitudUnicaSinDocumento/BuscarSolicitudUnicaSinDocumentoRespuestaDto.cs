namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;

/// <summary>Solicitud vigente de un <c>IdDependiente</c>, con su estado y entidad y sin documentos.</summary>
public class BuscarSolicitudUnicaSinDocumentoRespuestaDto
{
    public Guid Id { get; set; }
    public Guid EstadoId { get; set; }
    public BuscarSolicitudUnicaSinDocumentoEstadoDto? Estado { get; set; }
    public Guid EntidadId { get; set; }
    public BuscarSolicitudUnicaSinDocumentoEntidadDto? Entidad { get; set; }
    public Guid? SubEntidadId { get; set; }
    public Guid? TipoId { get; set; }
    public string? Usuario { get; set; }
    public Guid IdDependiente { get; set; }
    public string? Codigo { get; set; }
    public string? Identificacion { get; set; }
    public string? Celular { get; set; }
    public string? Email { get; set; }
    public string? EmailNotificantes { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? DescripcionIngresoGestorDocumental { get; set; }
    public string? SignUuid { get; set; }
    public string? DocId { get; set; }
    public string? UrlFirma { get; set; }
    public string? MotivoRechazo { get; set; }
    public int? SolicitudValida { get; set; }
    public int? Pagina { get; set; }
    public int? FirmarP12 { get; set; }
    public string? FirmanteFirmarP12 { get; set; }
}

/// <summary>Estado de la solicitud.</summary>
public class BuscarSolicitudUnicaSinDocumentoEstadoDto
{
    public Guid Id { get; set; }
    public string? Codigo { get; set; }
    public string? Descripcion { get; set; }
}

/// <summary>Entidad de firma de la solicitud con su configuración.</summary>
public class BuscarSolicitudUnicaSinDocumentoEntidadDto
{
    public Guid Id { get; set; }
    public string? Descripcion { get; set; }
    public int? Otp { get; set; }
    public string? TextoContenido { get; set; }
    public string? TextoAceptacion { get; set; }
    public string? TextoRechazo { get; set; }
    public string? TextoRecordatorio { get; set; }
    public string? TextoExpirado { get; set; }
    public int MesesVigencia { get; set; }
    public int Clase { get; set; }
    public int SubClase { get; set; }
    public string? TipoDocumento { get; set; }
    public int SubirGestorDocumental { get; set; }
    public int TipoDocumentoEnvio { get; set; }
    public string? PosicionFirma { get; set; }
}
