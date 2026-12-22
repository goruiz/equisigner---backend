using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.Aplicacion;

/// <summary>
/// Catálogo de aplicaciones cliente de Equisigner. Solo lectura desde la API.
/// </summary>
[Table("Aplicacion", Schema = "Equisigner")]
public class AplicacionEntidad : ISoftDelete, IAuditable
{
    [Key]
    public Guid Id { get; set; }

    /// <summary>Código con el que los sistemas externos (CRM) identifican a la aplicación; nulo si no se integra.</summary>
    public long? CodigoIntegracion { get; set; }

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
