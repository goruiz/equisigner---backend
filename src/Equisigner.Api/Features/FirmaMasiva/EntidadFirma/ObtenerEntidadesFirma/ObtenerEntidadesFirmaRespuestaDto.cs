namespace Equisigner.Features.FirmaMasiva.EntidadFirma.ObtenerEntidadesFirma;

/// <summary>
/// Representa el resumen de una entidad disponible para firma.
/// </summary>
public class ObtenerEntidadesFirmaRespuestaDto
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
}
