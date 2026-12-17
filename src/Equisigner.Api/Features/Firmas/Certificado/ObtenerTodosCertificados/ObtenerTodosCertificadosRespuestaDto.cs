namespace Equisigner.Features.Firmas.Certificado.ObtenerTodosCertificados;

public class ObtenerTodosCertificadosRespuestaDto
{
    public Guid Id { get; set; }
    public required string Nombre { get; set; }
    public required string Acronimo { get; set; }
    public bool Activo { get; set; }
}
