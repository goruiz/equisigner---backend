namespace Equisigner.Features.Firmas.Solicitud.Reproceso.RegistrarReproceso;

/// <summary>Respuesta con los datos del reproceso registrado.</summary>
public class RegistrarReprocesoRespuestaDto
{
    public Guid Id { get; set; }
    public Guid SolicitudIdDependiente { get; set; }
    public Guid EstadoId { get; set; }
    public DateTime Fecha { get; set; }
}
