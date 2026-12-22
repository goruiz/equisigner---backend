using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.Estado;

/// <summary>
/// Catálogo de estados de una solicitud. Cada estado se identifica de forma estable por su
/// <see cref="Codigo"/> (ver <c>CodigosCatalogo.Estados</c>). Solo lectura desde la API.
/// </summary>
[Table("Estado", Schema = "Equisigner")]
[Index(nameof(Codigo), IsUnique = true)]
public class EstadoEntidad : ISoftDelete, IAuditable
{
    [Key]
    public Guid Id { get; set; }

    /// <summary>Código estable e inmutable del estado (p. ej. <c>FIRMADO</c>).</summary>
    [Required, MaxLength(50)]
    public required string Codigo { get; set; }

    [MaxLength(200)]
    public required string Descripcion { get; set; }

    public bool Activo { get; set; } = true;

    // Auditoria (IAuditable)
    public DateTime FechaCreacion { get; set; }
    public Guid CreadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public Guid? ModificadoPor { get; set; }

    // Borrado logico (ISoftDelete)
    public bool EsEliminado { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    public Guid? EliminadoPor { get; set; }
}
