using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Equisigner.Features.Firmas.Solicitud;

/// <summary>
/// Solicitud de firma electronica individual. Es el nucleo del flujo de firma: generacion, firma (con/sin OTP),
/// rechazo, anulacion y reprocesos. Usa PK Guid; incluye SubEntidadId (FK adicional a Entidad).
/// </summary>
[Table("Solicitud", Schema = "Equisigner")]
public class SolicitudEntidad
{
    [Key]
    public Guid Id { get; set; }

    [ForeignKey(nameof(Estado))]
    public Guid EstadoId { get; set; }
    public Estado.EstadoEntidad? Estado { get; set; }

    [ForeignKey(nameof(Entidad))]
    public Guid EntidadId { get; set; }
    public Entidad.EntidadFirmaEntidad? Entidad { get; set; }

    /// <summary>Sub-entidad opcional.</summary>
    [ForeignKey(nameof(SubEntidad))]
    public Guid? SubEntidadId { get; set; }
    public Entidad.EntidadFirmaEntidad? SubEntidad { get; set; }

    [ForeignKey(nameof(Tipo))]
    public Guid? TipoId { get; set; }
    public Tipo.TipoEntidad? Tipo { get; set; }

    /// <summary>Usuario que origino la solicitud (texto libre; sin FK).</summary>
    [MaxLength(200)]
    public string? Usuario { get; set; }

    public Guid IdDependiente { get; set; }

    [MaxLength(100)]
    public string? Codigo { get; set; }

    [MaxLength(20)]
    public required string Identificacion { get; set; }

    [MaxLength(20)]
    public required string Celular { get; set; }

    [MaxLength(200)]
    public required string Email { get; set; }

    public DateTime FechaIngreso { get; set; }

    public DateTime FechaVigencia { get; set; }

    public int? IngresoGestorDocumental { get; set; }

    public string? DescripcionIngresoGestorDocumental { get; set; }

    [MaxLength(100)]
    public required string SignUuid { get; set; }

    public required string DocId { get; set; }

    [MaxLength(250)]
    public string? UrlFirma { get; set; }

    [MaxLength(300)]
    public string? MotivoRechazo { get; set; }

    public int? SolicitudValida { get; set; }

    public string? EmailNotificantes { get; set; }

    public int? Pagina { get; set; }

    public int? FirmarP12 { get; set; }

    [MaxLength(20)]
    public string? FirmanteFirmarP12 { get; set; }

    // Webhook de confirmacion de firma (requerimiento Smart Insurance Hub, 2026-12). Solo se
    // llena en el registro Guardado; en Firmado/Rechazado queda NULL. El resto de la configuracion
    // (secret, eventos, cabeceras...) y el estado de entrega se guardan en Equisigner.WebhookEnvio.
    // Sin "?" porque el proyecto no habilita nullable: las cadenas ya son columnas NULL.

    /// <summary>URL del webhook a notificar al completarse la firma.</summary>
    [MaxLength(2000)]
    public string WebhookUrl { get; set; }
}
