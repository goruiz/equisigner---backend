using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Dominio;
using Equisigner.Features.Firmas.Entidad;

namespace Equisigner.Features.Gestion.Dominio;

/// <summary>
/// Asignación de una entidad de firma (<see cref="EntidadFirmaEntidad"/>) a un grupo. La baja es lógica:
/// <see cref="ConexionActiva"/> = false conserva la fila (la entidad sigue listándose como inactiva) y se reactiva al volver a agregarla.
/// </summary>
[Table("GrupoEntidad", Schema = "Equisigner")]
[Index(nameof(GrupoId), nameof(EntidadId), IsUnique = true)]
public class GrupoEntidad : IAuditable
{
    [Key]
    public int Id { get; set; }

    [ForeignKey(nameof(Grupo))]
    public int GrupoId { get; set; }
    public Grupo Grupo { get; set; }

    [ForeignKey(nameof(Entidad))]
    public Guid EntidadId { get; set; }
    public EntidadFirmaEntidad Entidad { get; set; }

    public bool ConexionActiva { get; set; } = true;

    // Auditoría (IAuditable)
    public DateTime FechaCreacion { get; set; }
    public Guid CreadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public Guid? ModificadoPor { get; set; }
}
