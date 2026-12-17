namespace Equisigner.Features.Firmas.Certificado.ObtenerCertificadoPorAcronimo;

/// <summary>
/// Contenido de <c>datos</c> compatible con el legacy <c>Gestion/Certificado/ListarByAcronimo</c>
/// (<c>CertificadoDto</c>): el certificado y su archivo en Base64.
/// </summary>
public class ObtenerCertificadoPorAcronimoRespuestaDto
{
    public ObtenerCertificadoPorAcronimoCertificadoDto? Certificado { get; set; }

    /// <summary>Contenido del certificado (.pfx) en Base64.</summary>
    public string? Base64 { get; set; }
}

/// <summary>Certificado con los mismos nombres de propiedad que la entidad legacy.</summary>
public class ObtenerCertificadoPorAcronimoCertificadoDto
{
    public Guid Id { get; set; }
    public string? Nombre { get; set; }
    public string? Clave { get; set; }
    public string? Acronimo { get; set; }
    public byte[]? Archivo { get; set; }

    /// <summary>Equivalente al campo legacy <c>estado</c>.</summary>
    public bool Estado { get; set; }

    /// <summary>Equivalente al campo legacy <c>fecha</c>.</summary>
    public DateTime Fecha { get; set; }
}
