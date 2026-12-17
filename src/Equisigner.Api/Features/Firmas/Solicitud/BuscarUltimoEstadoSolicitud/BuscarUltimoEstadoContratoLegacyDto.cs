namespace Equisigner.Features.Firmas.Solicitud.BuscarUltimoEstadoSolicitud;

/// <summary>Sobre de respuesta para la consulta de ultimo estado por identificacion.</summary>
public sealed class BuscarUltimoEstadoSobreLegacyDto
{
    public BuscarUltimoEstadoDatosLegacyDto? Datos { get; set; }
    public int Codigo { get; set; }
    public string? Mensaje { get; set; }
    public string? TokenFirma { get; set; }
}

/// <summary>Datos de la solicitud, el cliente y los documentos consultados.</summary>
public sealed class BuscarUltimoEstadoDatosLegacyDto
{
    public Guid SolicitudId { get; set; }
    public BuscarUltimoEstadoSolicitudLegacyDto Solicitud { get; set; } = new();
    public BuscarUltimoEstadoClienteLegacyDto? Cliente { get; set; }
    public List<string> Documentos { get; set; } = [];
    public bool DocumentoValidacion { get; set; }
}

/// <summary>Proyeccion de la solicitud con la forma de la respuesta legacy.</summary>
public sealed class BuscarUltimoEstadoSolicitudLegacyDto
{
    public Guid Id { get; set; }
    public long? EstadoId { get; set; }
    public BuscarUltimoEstadoEstadoLegacyDto? Estado { get; set; }
    public long? EntidadId { get; set; }
    public BuscarUltimoEstadoEntidadLegacyDto? Entidad { get; set; }
    public long? SubEntidadId { get; set; }
    public object? SubEntidad { get; set; }
    public long? TipoId { get; set; }
    public object? Tipo { get; set; }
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
    public string? EmailNotificantes { get; set; }
    public int? Pagina { get; set; }
    public int? FirmarP12 { get; set; }
    public string? FirmanteFirmarP12 { get; set; }
}

/// <summary>Estado del catalogo, usando su identificador legacy cuando esta disponible.</summary>
public sealed class BuscarUltimoEstadoEstadoLegacyDto
{
    public long? Id { get; set; }
    public string? Descipcion { get; set; }
    public bool Estado { get; set; }
    public DateTime Fecha { get; set; }
}

/// <summary>Entidad de firma con los datos disponibles en el catalogo destino.</summary>
public sealed class BuscarUltimoEstadoEntidadLegacyDto
{
    public long? Id { get; set; }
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
    public long? AplicacionId { get; set; }
    public object? Aplicacion { get; set; }
    public int TipoDocumentoEnvio { get; set; }
    public string? PosicionFirma { get; set; }
    public bool? Estado { get; set; }
    public DateTime Fecha { get; set; }
}

/// <summary>Cliente con identificador actual y campos de auditoria disponibles.</summary>
public sealed class BuscarUltimoEstadoClienteLegacyDto
{
    public Guid Id { get; set; }
    public string? Identificacion { get; set; }
    public string? Nombres { get; set; }
    public string? ApellidoPaterno { get; set; }
    public string? ApellidoMaterno { get; set; }
    public string? Provincia { get; set; }
    public string? Ciudad { get; set; }
    public string? Direccion { get; set; }
    public bool? Estado { get; set; }
    public DateTime Fecha { get; set; }
}
