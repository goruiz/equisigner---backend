using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Gestion.Dominio;

/// <summary>Grupo que agrupa entidades de firma y usuarios; define qué solicitudes puede ver cada usuario no administrador.</summary>
[Table("Grupo", Schema = "Equisigner")]
public class Grupo : ISoftDelete, IAuditable
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public required string NombreGrupo { get; set; }

    public bool EstaActivo { get; set; } = true;

    // Auditoría (IAuditable)
    public DateTime FechaCreacion { get; set; }
    public Guid CreadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public Guid? ModificadoPor { get; set; }

    // Borrado lógico (ISoftDelete)
    public bool EsEliminado { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    public Guid? EliminadoPor { get; set; }
}
