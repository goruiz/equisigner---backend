using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.Cliente;

/// <summary>
/// Cliente de firmas electronicas migrado desde el sistema legacy Equisigner.
/// El saneamiento de valores por defecto ("...", "PICHINCHA", "QUITO") que el legacy aplicaba
/// en los setters de la entidad se traslada al Validador/Manejador de cada operacion
/// (ej. <c>EditarCliente</c>), no a la entidad.
/// </summary>
[Table("Cliente", Schema = "Equisigner")]
[Index(nameof(Identificacion), IsUnique = true)]
public class ClienteEntidad : ISoftDelete, IAuditable
{
    [Key]
    public Guid Id { get; set; }

    [MaxLength(20)]
    public required string Identificacion { get; set; }

    [MaxLength(200)]
    public string? Nombres { get; set; }

    [MaxLength(200)]
    public string? ApellidoPaterno { get; set; }

    [MaxLength(200)]
    public string? ApellidoMaterno { get; set; }

    [MaxLength(200)]
    public string? Provincia { get; set; }

    [MaxLength(200)]
    public string? Ciudad { get; set; }

    [MaxLength(200)]
    public string? Direccion { get; set; }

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
