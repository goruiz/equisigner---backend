namespace Equisigner.Features.Firmas.UsuarioPortal.Usuario.ModificarUsuarioPortal;

public class ModificarUsuarioPortalRespuestaDto
{
    public Guid Id { get; set; }
    public string? Nombre { get; set; }
    public string? Email { get; set; }
    public string? Rol { get; set; }
    public bool Activo { get; set; }
}
