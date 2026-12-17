using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.Certificado;

/// <summary>
/// Certificado digital utilizado para firmar documentos, migrado desde el sistema legacy
/// Equisigner. NOTA: por decisión del equipo, <see cref="Clave"/> (contraseña del certificado)
/// y <see cref="Archivo"/> (binario del certificado, ej. .pfx) se replican tal cual el legacy
/// (texto plano / binario sin cifrar), mismo criterio temporal aplicado a
/// <see cref="CatalogoCredenciales.CatalogoCredencialEntidad"/>; evaluar cifrado (Azure Key
/// Vault / Data Protection API) en una fase posterior.
/// </summary>
[Table("Certificado", Schema = "Equisigner")]
public class CertificadoEntidad : ISoftDelete, IAuditable
{
    [Key]
    public Guid Id { get; set; }

    [MaxLength(200)]
    public required string Nombre { get; set; }

    public required string Clave { get; set; }

    [MaxLength(100)]
    public required string Acronimo { get; set; }

    public required byte[] Archivo { get; set; }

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
