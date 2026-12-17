namespace Equisigner.Features.Firmas.UsuarioPortal.Usuario.ModificarUsuarioPortal;

public class ModificarUsuarioPortalSolicitudDto
{
    public required Guid UsuarioPortalId { get; set; }
    public required string Nombre { get; set; }
    public string? Rol { get; set; }
}
