using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Gestion.Dominio;

/// <summary>Usuario del portal interno con un permiso de visualización. El correo es único entre los usuarios no eliminados.</summary>
[Table("UsuarioEntidad", Schema = "Equisigner")]
public class UsuarioEntidad : ISoftDelete, IAuditable
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public required string Nombres { get; set; }

    [Required]
    [MaxLength(200)]
    public required string Apellidos { get; set; }

    [Required]
    [MaxLength(200)]
    public required string Email { get; set; }

    [ForeignKey(nameof(PermisoVisualizacion))]
    public int PermisoVisualizacionId { get; set; }
    public PermisoVisualizacion PermisoVisualizacion { get; set; }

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
