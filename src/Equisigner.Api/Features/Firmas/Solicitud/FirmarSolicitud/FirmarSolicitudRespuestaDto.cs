namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud;

/// <summary>
/// Sobre de respuesta compatible con el patron legacy <c>IRespuesta&lt;Entidades.Solicitud&gt;</c>
/// (equivalente a <c>SolicitudController.Firmar</c> / <c>Modelos/Solicitud.cs::Firmar</c>), usado
/// para que el front Angular legado (<c>firma-modelo.service.ts::firmarSolicitud</c>) siga
/// funcionando sin cambios.
/// </summary>
public class FirmarSolicitudRespuestaDto
{
    public int Codigo { get; set; }
    public string? Mensaje { get; set; }
    public FirmarSolicitudDatosDto? Datos { get; set; }
}

/// <summary>
/// Representa la nueva <c>Entidades.Solicitud</c> persistida por el legacy tras la firma exitosa.
/// </summary>
public class FirmarSolicitudDatosDto
{
    public required Guid Id { get; set; }
    public required Guid EstadoId { get; set; }
    public required Guid EntidadId { get; set; }
    public Guid? SubEntidadId { get; set; }
    public string? Codigo { get; set; }
    public required Guid IdDependiente { get; set; }
    public required string Identificacion { get; set; }
    public required string Email { get; set; }
    public string? Celular { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime FechaVigencia { get; set; }
    public int? IngresoGestorDocumental { get; set; }
    public string? DescripcionIngresoGestorDocumental { get; set; }
    public required string SignUuid { get; set; }
    public required string DocId { get; set; }
    public string? UrlFirma { get; set; }
    public string? MotivoRechazo { get; set; }
    public int? SolicitudValida { get; set; }
}
