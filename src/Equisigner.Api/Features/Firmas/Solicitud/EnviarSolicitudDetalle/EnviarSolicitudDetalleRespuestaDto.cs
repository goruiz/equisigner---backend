namespace Equisigner.Features.Firmas.Solicitud.EnviarSolicitudDetalle;

/// <summary>Datos del detalle de solicitud al que se envio la solicitud de firma.</summary>
public class EnviarSolicitudDetalleDatosDto
{
    public Guid Id { get; set; }
    public Guid? SolicitudId { get; set; }
    public string? Email { get; set; }
    public int? Orden { get; set; }
}
