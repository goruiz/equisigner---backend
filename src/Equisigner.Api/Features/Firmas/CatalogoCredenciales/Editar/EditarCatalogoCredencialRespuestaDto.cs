namespace Equisigner.Features.Firmas.CatalogoCredenciales.Editar;

public class EditarCatalogoCredencialRespuestaDto
{
    public Guid Id { get; set; }
    public required string Identificador { get; set; }
    public bool Activo { get; set; }
}
