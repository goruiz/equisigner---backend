namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.CrearSolicitud;

public class CrearSolicitudEclisoftSolicitudDto
{
    public required string Token { get; set; }
    public string? Nombres { get; set; }
    public string? ApellidoPaterno { get; set; }
    public string? ApellidoMaterno { get; set; }
    public string? Provincia { get; set; }
    public string? Ciudad { get; set; }
    public string? Direccion { get; set; }
    public string? Celular { get; set; }
    public string? Identificacion { get; set; }
    public string? Email { get; set; }
}
