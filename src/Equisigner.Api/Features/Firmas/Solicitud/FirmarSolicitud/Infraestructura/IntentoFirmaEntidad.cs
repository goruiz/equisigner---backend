using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;

/// <summary>Reserva durable de una operacion de firma externa.</summary>
[Table("IntentoFirma", Schema = "Equisigner")]
[Index(nameof(Tipo), nameof(GuidOrigen), IsUnique = true)]
public class IntentoFirmaEntidad
{
    [Key]
    public Guid Id { get; set; }
    [Required, MaxLength(20)]
    public required string Tipo { get; set; }
    public Guid GuidOrigen { get; set; }
    public Guid ContextoId { get; set; }
    [Required, MaxLength(20)]
    public required string Identificacion { get; set; }
    public DateTime FechaInicio { get; set; }
    [MaxLength(100)]
    public string? SignUuid { get; set; }
    public Guid? ResultadoId { get; set; }
    public DateTime? FechaFinalizacion { get; set; }
}
