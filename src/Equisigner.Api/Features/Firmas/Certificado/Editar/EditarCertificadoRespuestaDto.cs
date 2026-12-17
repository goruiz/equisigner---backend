namespace Equisigner.Features.Firmas.Certificado.Editar;

public class EditarCertificadoRespuestaDto
{
    public Guid Id { get; set; }
    public required string Nombre { get; set; }
    public required string Acronimo { get; set; }
    public bool Activo { get; set; }
}
