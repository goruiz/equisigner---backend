namespace Equisigner.Features.Firmas.UsuarioPortal.Usuario.VerificarUsuarioPortal;

/// <summary>Representa una opcion de menu asignada al usuario del portal verificado.</summary>
public class VerificarUsuarioPortalMenuDto
{
    public required Guid MenuId { get; set; }
    public string? Acronimo { get; set; }
    public string? Descripcion { get; set; }
    public string? Icono { get; set; }
    public string? Ruta { get; set; }
    public int? Orden { get; set; }
}

public class VerificarUsuarioPortalRespuestaDto
{
    public Guid UsuarioPortalId { get; set; }
    public required string Email { get; set; }
    public List<VerificarUsuarioPortalMenuDto> Menus { get; set; } = [];
}
