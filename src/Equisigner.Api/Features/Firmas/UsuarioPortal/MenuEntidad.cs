using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.UsuarioPortal;

/// <summary>
/// Catalogo de opciones de menu del portal administrativo/interno de Equisigner
/// Sin FKs salientes; es referenciado por <c>UsuarioPortalMenuEntidad</c>. Solo lectura desde la API por ahora.
/// </summary>
[Table("Menu", Schema = "Equisigner")]
public class MenuEntidad : ISoftDelete, IAuditable
{
    [Key]
    public Guid Id { get; set; }

    [MaxLength(200)]
    public string? Acronimo { get; set; }

    [MaxLength(200)]
    public string? Descripcion { get; set; }

    [MaxLength(200)]
    public string? Icono { get; set; }

    [MaxLength(200)]
    public string? Ruta { get; set; }

    public int? Orden { get; set; }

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
