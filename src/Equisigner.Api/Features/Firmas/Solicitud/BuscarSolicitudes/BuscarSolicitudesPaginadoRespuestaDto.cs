namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudes;

/// <summary>Solicitud de un listado paginado, con los datos completos de cabecera y sus firmantes (detalles).</summary>
public class BuscarSolicitudesPaginadoRespuestaDto
{
    public Guid Id { get; set; }
    public string? Codigo { get; set; }
    public string? Identificacion { get; set; }
    public string? Celular { get; set; }
    public string? Email { get; set; }
    public string? Usuario { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? SignUuid { get; set; }
    public string? DocId { get; set; }
    public string? UrlFirma { get; set; }
    public string? MotivoRechazo { get; set; }
    public int? SolicitudValida { get; set; }

    public Guid EstadoId { get; set; }
    public long? EstadoIdLegacy { get; set; }
    public string? EstadoDescripcion { get; set; }

    public Guid EntidadId { get; set; }
    public long? EntidadIdLegacy { get; set; }
    public string? EntidadDescripcion { get; set; }

    public Guid? TipoId { get; set; }
    public long? TipoIdLegacy { get; set; }
    public string? TipoDescripcion { get; set; }

    public List<BuscarSolicitudesPaginadoDetalleDto> Detalles { get; set; } = [];
}

/// <summary>Firmante (detalle) de una solicitud dentro de un listado paginado.</summary>
public class BuscarSolicitudesPaginadoDetalleDto
{
    public Guid Id { get; set; }
    public int? Orden { get; set; }
    public string? Email { get; set; }
    public Guid? EstadoId { get; set; }
    public long? EstadoIdLegacy { get; set; }
    public string? EstadoDescripcion { get; set; }
}
