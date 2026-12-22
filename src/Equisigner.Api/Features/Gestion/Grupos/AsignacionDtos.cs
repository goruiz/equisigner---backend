namespace Equisigner.Features.Gestion.Grupos;

/// <summary>Asignación de una entidad de firma a un grupo.</summary>
public class GrupoEntidadSolicitudDto
{
    public int GrupoId { get; set; }
    public Guid EntidadId { get; set; }
}

/// <summary>Asignación de un usuario (por su id) a un grupo.</summary>
public class GrupoUsuarioSolicitudDto
{
    public int GrupoId { get; set; }
    public int EntidadUsuarioId { get; set; }
}
