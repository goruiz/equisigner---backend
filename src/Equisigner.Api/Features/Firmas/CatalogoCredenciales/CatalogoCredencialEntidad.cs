using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.CatalogoCredenciales;

/// <summary>
/// Catálogo de credenciales de integración externa migrado desde el sistema legacy Equisigner.
/// Módulo de infraestructura interna (sin endpoint HTTP), consumido por otros Manejadores que
/// requieran credenciales de servicios externos (ej. microservicio Cliente). Se mantiene
/// sincronizado vía el motor ETL de <see cref="EtlMigracionDatos"/>.
/// NOTA: por decisión del equipo, <see cref="Token"/>, <see cref="Token2"/> y
/// <see cref="Contrasena"/> se replican en texto plano tal como en el legacy; evaluar cifrado
/// (Azure Key Vault / Data Protection API) en una fase posterior.
/// </summary>
[Table("CatalogoCredencial", Schema = "Equisigner")]
[Index(nameof(Identificador), IsUnique = true)]
public class CatalogoCredencialEntidad : ISoftDelete, IAuditable
{
    [Key]
    public Guid Id { get; set; }

    public string? Url { get; set; }

    public string? Token { get; set; }

    public string? Token2 { get; set; }

    [MaxLength(200)]
    public string? Usuario { get; set; }

    [MaxLength(200)]
    public string? Contrasena { get; set; }

    [MaxLength(100)]
    public string? Otp { get; set; }

    [MaxLength(100)]
    public required string Identificador { get; set; }

    [MaxLength(100)]
    public string? Entorno { get; set; }

    public string? PlantillaHtml { get; set; }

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
