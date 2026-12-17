namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;

/// <summary>
/// Contenido de <c>datos</c> compatible con el legacy <c>Gestion/Solicitud/Buscar/Unico/Guid/NoDocumento</c>
/// (<c>Solicitud.BuscarIdUnicoSinDocumento</c>). Los identificadores numericos del legacy se exponen
/// mediante <c>IdLegacy</c> para no afectar a las aplicaciones consumidoras.
/// </summary>
public class BuscarSolicitudUnicaSinDocumentoDatosDto
{
    public Guid SolicitudId { get; set; }
    public BuscarSolicitudUnicaSinDocumentoSolicitudDto Solicitud { get; set; } = new();
}

/// <summary>Proyeccion de la solicitud, con los mismos nombres y valores por defecto del legacy.</summary>
public class BuscarSolicitudUnicaSinDocumentoSolicitudDto
{
    public Guid Id { get; set; }
    public long EstadoId { get; set; }
    public BuscarSolicitudUnicaSinDocumentoEstadoDto? Estado { get; set; }
    public long EntidadId { get; set; }
    public BuscarSolicitudUnicaSinDocumentoEntidadDto? Entidad { get; set; }
    public long? SubEntidadId { get; set; } = 0;
    public long? TipoId { get; set; }
    public string? Usuario { get; set; }
    public Guid IdDependiente { get; set; }
    public string? Codigo { get; set; }
    public string? Identificacion { get; set; }
    public string? Celular { get; set; }
    public string? Email { get; set; }
    public DateTime? FechaIngreso { get; set; }
    public DateTime? FechaVigencia { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? DescripcionIngresoGestorDocumental { get; set; }
    public string? SignUuid { get; set; }
    public string? DocId { get; set; }
    public string? UrlFirma { get; set; }
    public string? MotivoRechazo { get; set; }
    public int? SolicitudValida { get; set; }
    public string? EmailNotificantes { get; set; } = string.Empty;
    public int? Pagina { get; set; }
    public int? FirmarP12 { get; set; }
    public string? FirmanteFirmarP12 { get; set; }
}

/// <summary>Estado de la solicitud (respeta la propiedad legacy <c>descipcion</c>).</summary>
public class BuscarSolicitudUnicaSinDocumentoEstadoDto
{
    public long Id { get; set; }
    public string? Descipcion { get; set; }
}

/// <summary>Entidad completa de la solicitud (respeta la propiedad legacy <c>descipcion</c>).</summary>
public class BuscarSolicitudUnicaSinDocumentoEntidadDto
{
    public long Id { get; set; }
    public string? Descipcion { get; set; }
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
    public string? TramaSubidaGestorDocumental { get; set; }
    public string? TramaDescargaGestorDocumental { get; set; }
    public long AplicacionId { get; set; }
    public object? Aplicacion { get; set; }
    public int TipoDocumentoEnvio { get; set; }
    public string? PosicionFirma { get; set; }
}
