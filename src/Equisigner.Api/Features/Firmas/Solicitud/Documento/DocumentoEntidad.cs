using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Equisigner.Core.Dominio;

namespace Equisigner.Features.Firmas.Solicitud.Documento;

/// <summary>
/// Documento binario (a firmar o ya firmado) asociado a una <see cref="SolicitudEntidad"/> y/o
/// <see cref="SolicitudDetalleEntidad"/>, migrado desde el sistema legacy Equisigner (tabla
/// original "Documento"). Usa PK long identity -> requiere tabla de correlacion.
/// El campo legacy <c>Base64</c> (tipo <c>image</c>, deprecado en SQL Server) se migra a
/// <c>varbinary(max)</c> (<c>byte[]</c> sin <c>[MaxLength]</c>), igual criterio que
/// <c>Certificado.Archivo</c> (Docs/08-Modulo-Certificado.md).
/// Esquema real de produccion (validado via sys.columns) incluye ademas <c>Estado</c> (bit) y
/// <c>Fecha</c> (datetimeoffset), no declarados en el codigo legacy C# (Entidades/Documento.cs).
/// Ver Docs/09-Modulo-NucleoFirmas.md del repo origen de Equisigner.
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

    public byte[]? Base64 { get; set; }

    /// <summary>Ruta relativa del archivo dentro de la carpeta compartida (null si aun se guarda en <see cref="Base64"/>).</summary>
    [MaxLength(500)]
    public string? RutaArchivo { get; set; }

    /// <summary>Tamano en bytes del archivo almacenado.</summary>
    public long? Tamano { get; set; }

    /// <summary>Hash SHA-256 (hexadecimal) del archivo almacenado.</summary>
    [MaxLength(64)]
    public string? HashSha256 { get; set; }

    public bool Activo { get; set; } = true;

    // Auditoria (IAuditable) - "Fecha" legacy se mapea a FechaCreacion
    public DateTime FechaCreacion { get; set; }
    public Guid CreadoPor { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public Guid? ModificadoPor { get; set; }
}
