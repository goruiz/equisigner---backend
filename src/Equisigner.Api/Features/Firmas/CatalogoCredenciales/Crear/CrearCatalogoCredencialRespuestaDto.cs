namespace Equisigner.Features.Firmas.CatalogoCredenciales.Crear;

public class CrearCatalogoCredencialRespuestaDto
{
    public Guid Id { get; set; }
    public required string Identificador { get; set; }
    public bool Activo { get; set; }
}
