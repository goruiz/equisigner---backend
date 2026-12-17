namespace Equisigner.Features.Firmas.Certificado.Crear;

public class CrearCertificadoRespuestaDto
{
    public Guid Id { get; set; }
    public required string Nombre { get; set; }
    public required string Acronimo { get; set; }
    public bool Activo { get; set; }
}
