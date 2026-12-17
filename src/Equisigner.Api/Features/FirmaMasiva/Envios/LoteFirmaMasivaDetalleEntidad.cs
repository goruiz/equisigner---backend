using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.FirmaMasiva.Envios;

/// <summary>
/// Fila de un lote de Firma Masiva: un destinatario con su PDF, que genera una solicitud en EquiSigner.
/// </summary>
[Table("LoteFirmaMasivaDetalle", Schema = "Equisigner")]
public sealed class LoteFirmaMasivaDetalleEntidad : IAuditable
{
    [Key]
    public Guid Id { get; set; }

    [ForeignKey(nameof(Lote))]
    public Guid LoteId { get; set; }

    public LoteFirmaMasivaEntidad? Lote { get; set; }

    public int FilaExcel { get; set; }

    [Required]
    [MaxLength(20)]
    public string Identificacion { get; set; } = string.Empty;

    [Required]
    [MaxLength(250)]
    public string Nombres { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Correo { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Celular { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? CorreoCopia { get; set; }

    [MaxLength(100)]
    public string? Codigo { get; set; }

    [Required]
    [MaxLength(260)]
    public string ArchivoPdf { get; set; } = string.Empty;

    public EstadoEnvioDetalle Estado { get; set; }

    /// <summary>
    /// Solicitud original creada en EquiSigner. Sin FK: Equisigner.Solicitud la administra otro módulo (y su ETL).
    /// </summary>
    public Guid? SolicitudId { get; set; }

    [MaxLength(1000)]
    public string? Error { get; set; }

    public int Intentos { get; set; }

    public DateTime? FechaEnvio { get; set; }

    /// <summary>
    /// Indica si el PDF firmado ya se copió a la carpeta OUT (paso ④c).
    /// </summary>
    public bool CopiadoSalida { get; set; }

    public DateTime? FechaCopiadoSalida { get; set; }

    public DateTime FechaCreacion { get; set; }
    public Guid CreadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public Guid? ModificadoPor { get; set; }
}
