namespace Equisigner.Features.Firmas.Solicitud.Reintento.RegistrarReintento;

/// <summary>Resultado del registro/actualizacion de un reintento de firma.</summary>
public class RegistrarReintentoRespuestaDto
{
    public long Id { get; set; }
    public Guid? SolicitudId { get; set; }
    public Guid? SolicitudDetalleId { get; set; }
    public int Numero { get; set; }
}
