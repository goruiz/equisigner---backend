using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.UsuarioPortal;

/// <summary>
/// Relacion N:N entre <see cref="UsuarioPortalEntidad"/> y <see cref="MenuEntidad"/>, migrada
/// desde el sistema legacy Equisigner (tabla original "UsuarioPortalMenu"). Define que opciones
/// de menu tiene habilitadas cada usuario del portal administrativo/interno.
/// </summary>
[Table("UsuarioPortalMenu", Schema = "Equisigner")]
[Index(nameof(UsuarioPortalId))]
[Index(nameof(MenuId))]
public class UsuarioPortalMenuEntidad : ISoftDelete, IAuditable
{
    [Key]
    public Guid Id { get; set; }

    [ForeignKey(nameof(UsuarioPortal))]
    public Guid UsuarioPortalId { get; set; }
    public UsuarioPortalEntidad? UsuarioPortal { get; set; }

    [ForeignKey(nameof(Menu))]
    public Guid MenuId { get; set; }
    public MenuEntidad? Menu { get; set; }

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
