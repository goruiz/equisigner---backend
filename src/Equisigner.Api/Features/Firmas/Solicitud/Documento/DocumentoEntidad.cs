using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.Solicitud.Documento;

/// <summary>
/// Documento binario (a firmar o ya firmado) asociado a una <see cref="SolicitudEntidad"/> y/o
/// <see cref="SolicitudDetalleEntidad"/>.
/// El contenido vive en el almacén de documentos (<see cref="RutaArchivo"/>); la tabla guarda solo sus metadatos.
/// </summary>
[Table("Documento", Schema = "Equisigner")]
public class DocumentoEntidad : IAuditable
{
    [Key]
    public Guid Id { get; set; }

    [ForeignKey(nameof(Solicitud))]
    public Guid? SolicitudId { get; set; }
    public SolicitudEntidad? Solicitud { get; set; }

    [ForeignKey(nameof(SolicitudDetalle))]
    public Guid? SolicitudDetalleId { get; set; }
    public SolicitudDetalleEntidad? SolicitudDetalle { get; set; }

    [MaxLength(200)]
    public required string Nombre { get; set; }

    [MaxLength(200)]
    public required string Extension { get; set; }

    [MaxLength(200)]
    public required string Tipo { get; set; }

    /// <summary>Ruta relativa del archivo dentro del almacén de documentos.</summary>
    [MaxLength(500)]
    public string? RutaArchivo { get; set; }

    /// <summary>Tamano en bytes del archivo almacenado.</summary>
    public long? Tamano { get; set; }

    /// <summary>Hash SHA-256 (hexadecimal) del archivo almacenado.</summary>
    [MaxLength(64)]
    public string? HashSha256 { get; set; }

    public bool Activo { get; set; } = true;

    // Auditoria (IAuditable)
    public DateTime FechaCreacion { get; set; }
    public Guid CreadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public Guid? ModificadoPor { get; set; }
}
