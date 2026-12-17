using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.FirmaMasiva.Envios;

/// <summary>
/// Lote de envío de Firma Masiva confirmado por un usuario: agrupa las filas Listo de una carga.
/// Los índices y conversiones se configuran en el bloque FirmaMasiva de BddEquisignerContext.
/// </summary>
[Table("LoteFirmaMasiva", Schema = "Equisigner")]
public sealed class LoteFirmaMasivaEntidad : IAuditable, ISoftDelete
{
    public const string IndiceClaveIdempotencia = "UX_LoteFirmaMasiva_ClaveIdempotencia";
    public const string IndiceEntidadEnProceso = "UX_LoteFirmaMasiva_EntidadEnProceso";

    [Key]
    public Guid Id { get; set; }

    [ForeignKey(nameof(Entidad))]
    public Guid EntidadId { get; set; }

    public EntidadFirmaEntidad? Entidad { get; set; }

    [Required]
    [MaxLength(100)]
    public string Descripcion { get; set; } = string.Empty;

    [Required]
    [MaxLength(260)]
    public string NombreArchivoExcel { get; set; } = string.Empty;

    /// <summary>
    /// Ruta de entrada relativa a la raíz vigente al confirmar el lote.
    /// </summary>
    [Required]
    [MaxLength(500)]
    public string RutaEntrada { get; set; } = string.Empty;

    /// <summary>
    /// Clave generada por el front para que un reintento de la misma confirmación no cree otro lote.
    /// </summary>
    public Guid ClaveIdempotencia { get; set; }

    public EstadoLoteFirmaMasiva Estado { get; set; }

    /// <summary>
    /// Verdadero desde que se crea el lote hasta que termina su procesamiento; bloquea otro envío de la entidad.
    /// </summary>
    public bool EnProceso { get; set; }

    public int TotalDocumentos { get; set; }
    public int Enviados { get; set; }
    public int Errores { get; set; }

    [MaxLength(200)]
    public string? UsuarioEmail { get; set; }

    [MaxLength(100)]
    public string? HangfireJobId { get; set; }

    public DateTime? FechaInicioProceso { get; set; }
    public DateTime? FechaFinProceso { get; set; }

    public List<LoteFirmaMasivaDetalleEntidad> Detalles { get; set; } = [];

    public DateTime FechaCreacion { get; set; }
    public Guid CreadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public Guid? ModificadoPor { get; set; }

    public bool EsEliminado { get; set; }
    public DateTime? FechaEliminacion { get; set; }
    public Guid? EliminadoPor { get; set; }
}
