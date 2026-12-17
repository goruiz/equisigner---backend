using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Firmas.Estado;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.Solicitud.Reproceso;

/// <summary>
/// Registro de un reproceso de firma solicitado manualmente sobre una Solicitud fallida,
/// migrado desde el sistema legacy Equisigner (tabla original "Reproceso").
/// </summary>
[Table("Reproceso", Schema = "Equisigner")]
[Index(nameof(EntidadId))]
[Index(nameof(EstadoId))]
public class ReprocesoEntidad : IAuditable
{
    [Key]
    public Guid Id { get; set; }

    [ForeignKey(nameof(Entidad))]
    public Guid EntidadId { get; set; }
    public EntidadFirmaEntidad? Entidad { get; set; }

    [ForeignKey(nameof(Estado))]
    public Guid EstadoId { get; set; }
    public EstadoEntidad? Estado { get; set; }

    public Guid SolicitudIdDependiente { get; set; }

    [MaxLength(20)]
    public required string Identificacion { get; set; }

    [MaxLength(300)]
    public required string Email { get; set; }

    public DateTime Fecha { get; set; }

    public string? Trama { get; set; }

    public string? Mensaje { get; set; }

    // Auditoria (IAuditable)
    public DateTime FechaCreacion { get; set; }
    public Guid CreadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public Guid? ModificadoPor { get; set; }
}
