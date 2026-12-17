namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMaestra;

/// <summary>Datos de salida tras generar una solicitud maestra de firma electronica.</summary>
public class CrearSolicitudMaestraRespuestaDto
{
    public required Guid Id { get; set; }
    public required string Identificacion { get; set; }
    public string? UrlFirma { get; set; }
    public required DateTime FechaVigencia { get; set; }
}
