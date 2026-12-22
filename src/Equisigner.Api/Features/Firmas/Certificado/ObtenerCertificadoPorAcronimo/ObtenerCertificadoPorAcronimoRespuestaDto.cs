namespace Equisigner.Features.Firmas.Certificado.ObtenerCertificadoPorAcronimo;

/// <summary>Certificado digital activo con su archivo (.pfx) en Base64.</summary>
public class ObtenerCertificadoPorAcronimoRespuestaDto
{
    public Guid Id { get; set; }
    public string? Nombre { get; set; }
    public string? Clave { get; set; }
    public string? Acronimo { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }

    /// <summary>Contenido del certificado (.pfx) en Base64.</summary>
    public string? ArchivoBase64 { get; set; }
}
