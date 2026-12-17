namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMasiva;

/// <summary>
/// Datos de entrada para el procesamiento masivo. Equivalente al legacy
/// <c>SolicitudDetalle.GenerarMasivo(List&lt;ViewModels.GenerarSolicitudDetalle&gt;)</c>:
/// cada elemento se persiste en SolicitudDetalle (no en Solicitud).
/// </summary>
public class CrearSolicitudMasivaSolicitudDto
{
    public required List<CrearSolicitudMasivaItemSolicitudDto> Solicitudes { get; set; } = [];
}
