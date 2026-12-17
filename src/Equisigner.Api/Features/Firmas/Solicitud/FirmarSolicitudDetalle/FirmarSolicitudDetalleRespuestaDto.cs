namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitudDetalle;

/// <summary>Sobre de respuesta compatible con el legacy <c>IRespuesta&lt;Entidades.SolicitudDetalle&gt;</c>.</summary>
public class FirmarSolicitudDetalleRespuestaDto
{
    public int Codigo { get; set; }
    public string? Mensaje { get; set; }
    public FirmarSolicitudDetalleDatosDto? Datos { get; set; }
}

/// <summary>Detalle de solicitud firmado persistido tras la firma exitosa.</summary>
public class FirmarSolicitudDetalleDatosDto
{
    public Guid Id { get; set; }
    public Guid? SolicitudId { get; set; }
    public Guid? EstadoId { get; set; }
    public Guid IdDependiente { get; set; }
    public string? Identificacion { get; set; }
    public string? Email { get; set; }
    public string? Celular { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? DescripcionIngresoGestorDocumental { get; set; }
    public string? SignUuid { get; set; }
    public string? DocId { get; set; }
    public int? SolicitudValida { get; set; }
    public int? Orden { get; set; }
}
