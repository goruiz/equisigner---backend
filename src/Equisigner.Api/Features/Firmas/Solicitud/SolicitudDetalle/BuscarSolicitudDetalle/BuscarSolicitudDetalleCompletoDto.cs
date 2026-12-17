using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

namespace Equisigner.Features.Firmas.Solicitud.SolicitudDetalle.BuscarSolicitudDetalle;

/// <summary>
/// Filtros de <c>SolicitudDetalle.Buscar</c> del legacy (<c>Buscar/Completo</c>).
/// </summary>
public class BuscarSolicitudDetalleCompletoSolicitudDto
{
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public Guid? EstadoId { get; set; }
    public long? EstadoLegacy { get; set; }
    public Guid? EntidadId { get; set; }
    public long? EntidadLegacy { get; set; }
    public string? Identificacion { get; set; }
    public string? Usuario { get; set; }
}

/// <summary>Elemento del resultado, con la misma forma anonima que retornaba el legacy.</summary>
public class BuscarSolicitudDetalleCompletoRespuestaDto
{
    public Guid SolicitudId { get; set; }
    public Guid SolicitudDetalleId { get; set; }
    public BuscarSolicitudDetalleCompletoMaestraDto SolicitudMaestra { get; set; } = null!;
    public BuscarSolicitudDetalleCompletoDetalleDto Solicitud { get; set; } = null!;
    public BuscarSolicitudDetalleCompletoClienteDto Cliente { get; set; } = null!;
}

public class BuscarSolicitudDetalleCompletoMaestraDto
{
    public Guid Id { get; set; }
    public Guid EntidadId { get; set; }
    public EntidadDetalleDto? Entidad { get; set; }
    public Guid? SubEntidadId { get; set; }
    public string? Codigo { get; set; }
    public string? Identificacion { get; set; }
    public string? Celular { get; set; }
    public string? Email { get; set; }
    public string? EmailNotificantes { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? SignUuid { get; set; }
    public string? DocId { get; set; }
    public string? UrlFirma { get; set; }
    public string? MotivoRechazo { get; set; }
    public int? SolicitudValida { get; set; }
    public string? Usuario { get; set; }
    public string? FirmanteFirmarP12 { get; set; }
    public int? FirmarP12 { get; set; }
    public int? Pagina { get; set; }
}

public class BuscarSolicitudDetalleCompletoDetalleDto
{
    public Guid Id { get; set; }
    public Guid? EstadoId { get; set; }
    public EstadoDetalleDto? Estado { get; set; }
    public string? Identificacion { get; set; }
    public string? Celular { get; set; }
    public string? Email { get; set; }
    public string? EmailNotificantes { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? SignUuid { get; set; }
    public string? DocId { get; set; }
    public string? UrlFirma { get; set; }
    public string? MotivoRechazo { get; set; }
    public int? SolicitudValida { get; set; }
    public string? Usuario { get; set; }
    public int? Orden { get; set; }
    public Guid IdDependiente { get; set; }
}

public class BuscarSolicitudDetalleCompletoClienteDto
{
    public Guid Id { get; set; }
    public string? Identificacion { get; set; }
    public string? Nombres { get; set; }
    public string? ApellidoPaterno { get; set; }
    public string? ApellidoMaterno { get; set; }
    public string? Provincia { get; set; }
    public string? Ciudad { get; set; }
    public string? Direccion { get; set; }
}
