using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.Estado;

/// <summary>
/// Catalogo de estados de una Solicitud, migrado desde el sistema legacy Equisigner (tabla
/// original "Estado"). Solo lectura desde la API; se mantiene sincronizado via el motor ETL de
/// <see cref="EtlMigracionDatos"/>.
/// </summary>
[Table("Estado", Schema = "Equisigner")]
[Index(nameof(IdLegacy), IsUnique = true)]
public class EstadoEntidad : ISoftDelete, IAuditable
{
    [Key]
    public Guid Id { get; set; }

    [MaxLength(200)]
    public required string Descripcion { get; set; }

    public bool Activo { get; set; } = true;

    /// <summary>
    /// Identificador legacy (tabla Estado del sistema Equisigner original). Reemplaza a la
    /// tabla de correlacion EstadoCorrelacionId; nulo para registros creados directamente en destino.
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
