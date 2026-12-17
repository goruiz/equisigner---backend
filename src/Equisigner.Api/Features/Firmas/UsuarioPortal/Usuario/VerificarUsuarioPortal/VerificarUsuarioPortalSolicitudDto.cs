namespace Equisigner.Features.Firmas.UsuarioPortal.Usuario.VerificarUsuarioPortal;

public class VerificarUsuarioPortalSolicitudDto
{
    public required string Email { get; set; }
    public string? Nombre { get; set; }
    public string? Rol { get; set; }
}
