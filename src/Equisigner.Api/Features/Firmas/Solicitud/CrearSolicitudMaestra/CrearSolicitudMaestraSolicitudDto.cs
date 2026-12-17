namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMaestra;

/// <summary>
/// Datos de entrada para generar una solicitud "maestra" de firma electronica.
/// Equivalente al legacy <c>Solicitud.GenerarMaestra(ViewModels.GenerarFirma)</c>
/// (Modelos/Solicitud.cs): la Identificacion se autogenera y la solicitud queda marcada como
/// TipoId = Maestra con IdDependiente apuntando a si misma.
/// </summary>
public class CrearSolicitudMaestraSolicitudDto
{
    /// <summary>Identificador legacy (long) de la Entidad; se resuelve al Guid destino via IdLegacy.</summary>
    public long EntidadId { get; set; }

    /// <summary>Identificador Guid de la Entidad (alternativa a EntidadId).</summary>
    public Guid? EntidadGuid { get; set; }
    public string? Usuario { get; set; }
    public string? Codigo { get; set; }
    public required string Celular { get; set; }
    public required string Email { get; set; }
    public string? EmailNotificantes { get; set; }

    /// <summary>Documentos a asociar a la solicitud (maximo 10, igual que el flujo legacy).</summary>
    public List<CrearSolicitudMaestraArchivoDto> Archivos { get; set; } = [];
}
