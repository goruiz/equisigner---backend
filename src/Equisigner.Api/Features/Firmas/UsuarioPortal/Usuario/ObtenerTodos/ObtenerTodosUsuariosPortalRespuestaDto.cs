namespace Equisigner.Features.Firmas.UsuarioPortal.Usuario.ObtenerTodos;

/// <summary>Representa un usuario del portal administrativo/interno de Equisigner.</summary>
public class ObtenerTodosUsuariosPortalRespuestaDto
{
    public required Guid Id { get; set; }
    public string? Nombre { get; set; }
    public string? Email { get; set; }
    public string? Rol { get; set; }
    public required bool Activo { get; set; }
}
