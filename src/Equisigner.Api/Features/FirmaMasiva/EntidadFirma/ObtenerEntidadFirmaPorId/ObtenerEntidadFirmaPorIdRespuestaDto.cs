namespace Equisigner.Features.FirmaMasiva.EntidadFirma.ObtenerEntidadFirmaPorId;

/// <summary>
/// Representa el detalle de una entidad disponible para firma.
/// </summary>
public class ObtenerEntidadFirmaPorIdRespuestaDto
{
    /// <summary>Identificador único de la entidad.</summary>
    public Guid Id { get; set; }

    /// <summary>Identificador de la entidad en el sistema legacy.</summary>
    public long? IdLegacy { get; set; }

    /// <summary>Descripción del tipo de documento.</summary>
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>Identificador de la aplicación asociada.</summary>
    public Guid AplicacionId { get; set; }

    /// <summary>Descripción de la aplicación asociada.</summary>
    public string AplicacionDescripcion { get; set; } = string.Empty;

    /// <summary>Meses de vigencia del documento.</summary>
    public int MesesVigencia { get; set; }

    /// <summary>Indica si la entidad requiere OTP.</summary>
    public bool RequiereOtp { get; set; }

    /// <summary>Indica si el documento se sube al gestor documental.</summary>
    public bool SubirGestorDocumental { get; set; }

    /// <summary>Texto del contenido del correo.</summary>
    public string? TextoContenido { get; set; }

    /// <summary>Texto de aceptación del correo.</summary>
    public string? TextoAceptacion { get; set; }

    /// <summary>Texto de rechazo del correo.</summary>
    public string? TextoRechazo { get; set; }

    /// <summary>Texto del recordatorio del correo.</summary>
    public string? TextoRecordatorio { get; set; }

    /// <summary>Texto mostrado cuando el documento expira.</summary>
    public string? TextoExpirado { get; set; }

    /// <summary>Posición de la firma en el documento.</summary>
    public string? PosicionFirma { get; set; }

    /// <summary>Tipo de documento.</summary>
    public string? TipoDocumento { get; set; }

    /// <summary>Tipo de envío del documento.</summary>
    public int TipoDocumentoEnvio { get; set; }

    /// <summary>Fecha de creación.</summary>
    public DateTime FechaCreacion { get; set; }

    /// <summary>Fecha de última modificación.</summary>
    public DateTime? FechaModificacion { get; set; }
}
