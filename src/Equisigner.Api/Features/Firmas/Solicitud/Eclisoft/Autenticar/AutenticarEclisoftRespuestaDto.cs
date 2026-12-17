namespace Equisigner.Features.Firmas.Solicitud.Eclisoft.Autenticar;

public class AutenticarEclisoftRespuestaDto
{
    public bool Exitoso { get; set; }
    public string? IdToken { get; set; }
    public string? Otp { get; set; }
    public string? Mensaje { get; set; }
}
