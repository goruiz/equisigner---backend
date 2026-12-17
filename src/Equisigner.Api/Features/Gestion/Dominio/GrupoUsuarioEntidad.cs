using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Gestion.Dominio;

/// <summary>
/// Asignación de un usuario (<see cref="UsuarioEntidad"/>) a un grupo. La baja es lógica mediante <see cref="ConexionActiva"/>
/// (mismo criterio que <see cref="GrupoEntidad"/>).
/// </summary>
[Table("GrupoUsuarioEntidad", Schema = "Equisigner")]
[Index(nameof(GrupoId), nameof(UsuarioEntidadId), IsUnique = true)]
public class GrupoUsuarioEntidad : IAuditable
{
    [Key]
    public int Id { get; set; }

    [ForeignKey(nameof(Grupo))]
    public int GrupoId { get; set; }
    public Grupo Grupo { get; set; }

    [ForeignKey(nameof(UsuarioEntidad))]
    public int UsuarioEntidadId { get; set; }
    public UsuarioEntidad UsuarioEntidad { get; set; }

    public bool ConexionActiva { get; set; } = true;

    // Auditoría (IAuditable)
    public DateTime FechaCreacion { get; set; }
    public Guid CreadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public Guid? ModificadoPor { get; set; }
}
