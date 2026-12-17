using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.Tipo;

/// <summary>
/// Catalogo de tipos migrado desde el sistema legacy Equisigner (tabla original "Tipo",
/// referenciada por "Solicitud"). Solo lectura desde la API (no se exponen operaciones de
/// Crear/Editar/Eliminar); se mantiene sincronizado via el motor ETL de
/// <see cref="EtlMigracionDatos"/>.
/// </summary>
[Table("Tipo", Schema = "Equisigner")]
public class TipoEntidad : ISoftDelete, IAuditable
{
    [Key]
    public Guid Id { get; set; }

    [MaxLength(200)]
    public required string Descripcion { get; set; }

    public bool Activo { get; set; } = true;

    /// <summary>
    /// Identificador legacy (tabla Tipo del sistema Equisigner original). Reemplaza a la
    /// tabla de correlacion TipoCorrelacionId; nulo para registros creados directamente en destino.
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
