namespace Equisigner.Features.Firmas.Solicitud.Documento.SubirDocumentoGestorDocumental;

/// <summary>
/// Datos necesarios para armar la trama de subida de un documento al Gestor Documental externo,
/// equivalente al DTO legacy <c>Entidades.GestorDocumental.SubirDocumento.SBSolicitud</c>.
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
    /// Equivalente a <c>parametros.Codigo</c> del legacy: numero de reclamo (Finiquito) o Idpv
    /// (Poliza/PolizaVida), usado para enriquecer la trama via <c>IConsultaCrmClient</c>.
    /// </summary>
    public string? Codigo { get; set; }

    /// <summary>Equivalente a <c>parametros.FechaFirma</c> del legacy, usado en el nombre de archivo de Finiquito.</summary>
    public string? FechaFirma { get; set; }
}
