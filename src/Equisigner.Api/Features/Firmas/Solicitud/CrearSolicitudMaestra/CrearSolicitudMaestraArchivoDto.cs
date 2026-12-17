namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudMaestra;

/// <summary>Archivo a asociar a una solicitud maestra de firma.</summary>
public class CrearSolicitudMaestraArchivoDto
{
    public required string Nombre { get; set; }
    public required string Extension { get; set; }
    public required string Tipo { get; set; }
    public required byte[] Base64 { get; set; }
}
