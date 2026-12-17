namespace Equisigner.Features.Firmas.CatalogoCredenciales.ObtenerTodosCatalogoCredenciales;

public class ObtenerTodosCatalogoCredencialesRespuestaDto
{
    public Guid Id { get; set; }
    public required string Identificador { get; set; }
    public string? Entorno { get; set; }
    public bool Activo { get; set; }
}
