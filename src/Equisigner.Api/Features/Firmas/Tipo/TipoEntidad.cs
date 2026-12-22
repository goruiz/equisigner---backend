using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.Tipo;

/// <summary>
/// Catálogo de tipos de solicitud (maestra o normal). Se identifica de forma estable por su
/// <see cref="Codigo"/> (ver <c>CodigosCatalogo.Tipos</c>). Solo lectura desde la API.
/// </summary>
[Table("Tipo", Schema = "Equisigner")]
[Index(nameof(Codigo), IsUnique = true)]
public class TipoEntidad : ISoftDelete, IAuditable
{
    [Key]
    public Guid Id { get; set; }

    /// <summary>Código estable e inmutable del tipo (p. ej. <c>NORMAL</c>).</summary>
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
