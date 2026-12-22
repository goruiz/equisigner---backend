namespace Equisigner.Features.Firmas.Tipo.ObtenerTodosTipos;

/// <summary>Representa un tipo del catalogo Equisigner.</summary>
public class ObtenerTodosTiposRespuestaDto
{
    public required Guid Id { get; set; }
    public required string Codigo { get; set; }
    public required string Descripcion { get; set; }
    public required bool Activo { get; set; }
}
