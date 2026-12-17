using Equisigner.Features.Firmas.Solicitud.Crear;

namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudesMasivas;

/// <summary>
/// Lote de solicitudes completas a generar. Equivalente al <c>List&lt;ViewModels.GenerarFirma&gt;</c>
/// de <c>Solicitud/Generar/Masivo</c> del legacy.
/// </summary>
public class CrearSolicitudesMasivasSolicitudDto
{
    public List<CrearSolicitudSolicitudDto> Solicitudes { get; set; } = [];
}
