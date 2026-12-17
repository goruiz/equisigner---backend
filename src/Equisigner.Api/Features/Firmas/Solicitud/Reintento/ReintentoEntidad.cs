using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Equisigner.Features.Firmas.Solicitud;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.Solicitud.Reintento;

/// <summary>
/// Registro de trazabilidad de intentos fallidos al firmar/reprocesar una solicitud, migrado
/// desde el sistema legacy Equisigner (tabla original "Reintento", <c>Entidades/Reintento.cs</c>).
/// Se crea/actualiza cada vez que un intento de firma falla dentro del ciclo de reintentos
/// (equivalente a <c>modeloReintento.Gestionar(reintento, tipo)</c> invocado desde
/// <c>Solicitud.Firmar</c>/<c>Solicitud.FirmarReproceso</c> del legacy). Usa PK <see cref="long"/>
/// autoincremental igual que el legacy, y referencia opcionalmente a la Solicitud o a su detalle
/// (masivos), nunca ambas a la vez.
/// </summary>
[Table("Reintento", Schema = "Equisigner")]
public class ReintentoEntidad : IAuditable
{
    [Key]
    public long Id { get; set; }

    [ForeignKey(nameof(Solicitud))]
    public Guid? SolicitudId { get; set; }
    public SolicitudEntidad? Solicitud { get; set; }

    [ForeignKey(nameof(SolicitudDetalle))]
    public Guid? SolicitudDetalleId { get; set; }
    public SolicitudDetalleEntidad? SolicitudDetalle { get; set; }

    [Required]
    public int Numero { get; set; }

    [Required]
    public string Trama { get; set; } = string.Empty;

    [Required]
    public string Error { get; set; } = string.Empty;

    // Auditoria (IAuditable)
    public DateTime FechaCreacion { get; set; }
    public Guid CreadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public Guid? ModificadoPor { get; set; }
}
