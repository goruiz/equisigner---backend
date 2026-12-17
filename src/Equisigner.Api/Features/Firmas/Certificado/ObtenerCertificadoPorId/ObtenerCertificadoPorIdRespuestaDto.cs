namespace Equisigner.Features.Firmas.Certificado.ObtenerCertificadoPorId;

public class ObtenerCertificadoPorIdRespuestaDto
{
    public Guid Id { get; set; }
    public required string Nombre { get; set; }
    public required string Clave { get; set; }
    public required string Acronimo { get; set; }
    public required byte[] Archivo { get; set; }
    public bool Activo { get; set; }
}
