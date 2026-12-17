namespace Equisigner.Features.Firmas.UsuarioPortal.UsuarioMenu.ObtenerPorUsuarioPortal;

/// <summary>Representa una opcion de menu asignada a un usuario del portal.</summary>
public class ObtenerMenusPorUsuarioPortalRespuestaDto
{
    public required Guid MenuId { get; set; }
    public string? Acronimo { get; set; }
    public string? Descripcion { get; set; }
    public string? Icono { get; set; }
    public string? Ruta { get; set; }
    public int? Orden { get; set; }
}
