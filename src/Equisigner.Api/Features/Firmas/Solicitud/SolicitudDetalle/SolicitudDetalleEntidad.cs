using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Equisigner.Features.Firmas.Solicitud;

/// <summary>
/// Detalle de una Solicitud masiva (agrupa multiples firmantes bajo una misma solicitud padre),
/// migrado desde el sistema legacy Equisigner (tabla original "SolicitudDetalle"). Analogo a
/// <see cref="SolicitudEntidad"/> pero referenciado desde una Solicitud maestra.
/// </summary>
[Table("SolicitudDetalle", Schema = "Equisigner")]
public class SolicitudDetalleEntidad
{
    [Key]
    public Guid Id { get; set; }

    [ForeignKey(nameof(Solicitud))]
    public Guid? SolicitudId { get; set; }
    public SolicitudEntidad? Solicitud { get; set; }

    [ForeignKey(nameof(Estado))]
    public Guid? EstadoId { get; set; }
    public Estado.EstadoEntidad? Estado { get; set; }

    public Guid IdDependiente { get; set; }

    [MaxLength(20)]
    public string? Identificacion { get; set; }

    [MaxLength(20)]
    public string? Celular { get; set; }

    [MaxLength(200)]
    public string? Email { get; set; }

    public DateTime FechaIngreso { get; set; }

    public DateTime FechaVigencia { get; set; }

    public int? IngresoGestorDocumental { get; set; }

    public string? DescripcionIngresoGestorDocumental { get; set; }

    [MaxLength(100)]
    public string? SignUuid { get; set; }

    public string? DocId { get; set; }

    [MaxLength(250)]
    public string? UrlFirma { get; set; }

    [MaxLength(300)]
    public string? MotivoRechazo { get; set; }

    public int? SolicitudValida { get; set; }

    public string? EmailNotificantes { get; set; }

    public int? Orden { get; set; }

    [MaxLength(200)]
    public string? Usuario { get; set; }
}
