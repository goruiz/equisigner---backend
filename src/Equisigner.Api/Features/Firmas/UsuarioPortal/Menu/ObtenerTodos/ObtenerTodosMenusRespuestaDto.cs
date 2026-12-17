namespace Equisigner.Features.Firmas.UsuarioPortal.Menu.ObtenerTodos;

/// <summary>Representa una opcion de menu del portal administrativo/interno de Equisigner.</summary>
public class ObtenerTodosMenusRespuestaDto
{
    public required Guid Id { get; set; }
    public string? Acronimo { get; set; }
    public string? Descripcion { get; set; }
    public string? Icono { get; set; }
    public string? Ruta { get; set; }
    public int? Orden { get; set; }
}
