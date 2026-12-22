namespace Equisigner.Features.Firmas.Solicitud.Documento.SubirDocumentoGestorDocumental;

/// <summary>
/// Datos necesarios para armar la trama de subida de un documento al Gestor Documental externo,
/// </summary>
public class SubirDocumentoGestorDocumentalDto
{
    public required string Identificacion { get; set; }

    public required string Nombre { get; set; }

    public required string Tipo { get; set; }

    public required int Clase { get; set; }

    public required int SubClase { get; set; }

    public string? TipoDocumento { get; set; }

    public required string NombreArchivo { get; set; }

    public required string ExtensionArchivo { get; set; }

    public required string ArchivoBase64 { get; set; }

    /// <summary>
    /// Numero de reclamo (Finiquito) o Idpv
    /// (Poliza/PolizaVida), usado para enriquecer la trama via <c>IConsultaCrmClient</c>.
    /// </summary>
    public string? Codigo { get; set; }

    /// <summary>Fecha de firma, usada en el nombre de archivo de Finiquito.</summary>
    public string? FechaFirma { get; set; }
}
