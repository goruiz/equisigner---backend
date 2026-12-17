using Equisigner.Features.Gestion.Dominio;

namespace Equisigner.Features.Gestion.Grupos;

/// <summary>Grupo de entidades y usuarios.</summary>
public class GrupoRespuestaDto
{
    public int Id { get; set; }
    public string NombreGrupo { get; set; }
    public bool EstaActivo { get; set; }

    internal static GrupoRespuestaDto Desde(Grupo grupo) => new() { Id = grupo.Id, NombreGrupo = grupo.NombreGrupo, EstaActivo = grupo.EstaActivo };
}
