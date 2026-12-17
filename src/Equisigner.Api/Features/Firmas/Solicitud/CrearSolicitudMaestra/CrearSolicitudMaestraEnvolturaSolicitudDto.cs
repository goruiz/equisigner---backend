namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMaestra;

/// <summary>
/// Cuerpo enviado por el front para generar una solicitud maestra.
/// Los campos adicionales del front se ignoran.
/// </summary>
public class CrearSolicitudMaestraEnvolturaSolicitudDto
{
    /// <summary>Identificador (Guid) de la entidad.</summary>
    public string? Entidad { get; set; }
    public string? Codigo { get; set; }
    public string? Email { get; set; }
    public string? Celular { get; set; }
    public string? EmailNotificantes { get; set; }
    public string? Usuario { get; set; }

    /// <summary>Documentos PDF en base64.</summary>
    public List<string>? Archivo { get; set; }
}
