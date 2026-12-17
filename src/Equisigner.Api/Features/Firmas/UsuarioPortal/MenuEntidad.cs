using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.UsuarioPortal;

/// <summary>
/// Catalogo de opciones de menu del portal administrativo/interno de Equisigner, migrado desde
/// el sistema legacy (tabla original "Menu"). Sin FKs salientes; es referenciado por
/// <c>UsuarioPortalMenuEntidad</c>. Solo lectura desde la API por ahora; se mantiene sincronizado
/// via el motor ETL de <see cref="EtlMigracionDatos"/>.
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

    /// <summary>
    /// Identificador legacy (tabla Menu del sistema Equisigner original). Reemplaza a la
    /// tabla de correlacion MenuCorrelacionId; nulo para registros creados directamente en destino.
    /// </summary>
    public long? IdLegacy { get; set; }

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
