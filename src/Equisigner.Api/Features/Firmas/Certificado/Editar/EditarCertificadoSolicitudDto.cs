namespace Equisigner.Features.Firmas.Certificado.Editar;

public class EditarCertificadoSolicitudDto
{
    public required string Nombre { get; set; }
    public required string Clave { get; set; }
    public required string Acronimo { get; set; }
    public required byte[] Archivo { get; set; }
    public bool Activo { get; set; }
}
