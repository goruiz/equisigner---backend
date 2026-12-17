namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.SubirDocumento;

public class SubirDocumentoEclisoftSolicitudDto
{
    public required string Token { get; set; }
    public required string SignUuid { get; set; }
    public required string NombreArchivo { get; set; }
    public required byte[] Contenido { get; set; }
}
