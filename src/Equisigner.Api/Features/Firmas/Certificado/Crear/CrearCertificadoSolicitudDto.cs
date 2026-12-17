namespace Equisigner.Features.Firmas.Certificado.Crear;

public class CrearCertificadoSolicitudDto
{
    public required string Nombre { get; set; }
    public required string Clave { get; set; }
    public required string Acronimo { get; set; }
    public required byte[] Archivo { get; set; }
}
