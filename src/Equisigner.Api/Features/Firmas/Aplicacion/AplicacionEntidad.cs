using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.Aplicacion;

/// <summary>
/// Catálogo de aplicaciones migrado desde el sistema legacy Equisigner. Solo lectura desde la
/// API; se mantiene sincronizado vía el motor ETL de <see cref="EtlMigracionDatos"/>.
/// </summary>
[Table("Aplicacion", Schema = "Equisigner")]
public class AplicacionEntidad : ISoftDelete, IAuditable
{
    [Key]
    public Guid Id { get; set; }

    /// <summary>
    /// Identificador legacy (long, tabla <c>dbo.Aplicacion</c> del sistema Equisigner original).
    /// Nulo para registros creados directamente en destino. Reemplaza a la extinta tabla de
    /// correlacion <c>AplicacionCorrelacionId</c>.
    /// </summary>
    public long? IdLegacy { get; set; }

    [MaxLength(200)]
    public required string Descripcion { get; set; }

    public string? UrlRedireccion { get; set; }

    public string? Metodos { get; set; }

    public bool Activo { get; set; } = true;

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
