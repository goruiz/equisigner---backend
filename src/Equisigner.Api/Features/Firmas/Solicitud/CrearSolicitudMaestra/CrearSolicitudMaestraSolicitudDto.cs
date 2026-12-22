namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMaestra;

/// <summary>
/// Datos de entrada para generar una solicitud "maestra" de firma electronica: la Identificacion se
/// autogenera y la solicitud queda marcada como tipo Maestra, apuntando a si misma.
/// </summary>
public class CrearSolicitudMaestraSolicitudDto
{
    /// <summary>Identificador de la entidad de firma.</summary>
    public required Guid EntidadId { get; set; }
    public string? Usuario { get; set; }
    public string? Codigo { get; set; }
    public required string Celular { get; set; }
    public required string Email { get; set; }
    public string? EmailNotificantes { get; set; }

    /// <summary>Documentos PDF a asociar (maximo 10); en JSON se envian como cadenas Base64.</summary>
    public List<byte[]> Archivo { get; set; } = [];
}
