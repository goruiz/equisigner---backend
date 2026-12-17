using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.Dominio;

/// <summary>
/// Catálogo de permisos de visualización del portal interno. Los identificadores son fijos (no identidad) y se siembran con
/// <c>HasData</c>: 1 = Visualizador, 2 = Administrador (alineados con <c>ConstantesLegacy.PermisosDeVisualizacion</c>).
/// La descripción "Administrador" es la que el frontend compara de forma exacta para conceder acceso de administración.
/// </summary>
[Table("PermisoVisualizacion", Schema = "Equisigner")]
[Index(nameof(Descripcion), IsUnique = true)]
public class PermisoVisualizacion
{
    /// <summary>Descripción del permiso con acceso de administración (comparación exacta en el frontend).</summary>
    public const string DescripcionAdministrador = "Administrador";

    /// <summary>Descripción del permiso de solo consulta de solicitudes.</summary>
    public const string DescripcionVisualizador = "Visualizador";

    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public required string Descripcion { get; set; }
}
