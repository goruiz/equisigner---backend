namespace Equisigner.Features.Firmas.Certificado.Crear;

/// <summary>Contrato enviado por el front: datos del certificado y archivo PFX en base64.</summary>
public class CrearCertificadoEnvolturaSolicitudDto
{
    /// <summary>Datos del certificado.</summary>
    public CrearCertificadoDatosDto? Certificado { get; set; }

    /// <summary>Archivo PFX codificado en base64.</summary>
    public string? Base64 { get; set; }
}

/// <summary>Datos descriptivos del certificado enviados por el front.</summary>
public class CrearCertificadoDatosDto
{
    public int Id { get; set; }
    public string? Nombre { get; set; }
    public string? Clave { get; set; }
    public string? Acronimo { get; set; }
    public string? Archivo { get; set; }
}
