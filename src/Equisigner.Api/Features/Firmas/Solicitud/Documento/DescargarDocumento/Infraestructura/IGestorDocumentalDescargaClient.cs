namespace Equisigner.Features.Firmas.Solicitud.Documento.DescargarDocumento.Infraestructura;

/// <summary>
/// Cliente de infraestructura para la integracion con el Gestor Documental externo,
/// equivalente a <c>Modelos/GestorDocumental.cs::DescargarDocumento/DescargarDocumentoAlterno</c>
/// del legacy Equisigner. Se aisla la integracion externa del Manejador de negocio, segun la
/// skill refactorizar-legacy.
/// </summary>
public interface IGestorDocumentalDescargaClient
{
    /// <summary>
    /// Descarga el documento vía el endpoint REST estandar del Gestor Documental
    /// (credencial <c>DESCARGARDOCUMENTOGESTORDOCUMENTAL</c>). Retorna el contenido en Base64
    /// si la respuesta es exitosa (<c>code == 200</c>), o <c>null</c> en cualquier otro caso.
    /// </summary>
    Task<string?> DescargarDocumentoAsync(string url, string token, string token2, string trama, CancellationToken cancellationToken = default);

    /// <summary>
    /// Descarga el documento vía el servicio SOAP alterno del Gestor Documental (usado por la
    /// entidad Fianzas, credencial <c>DESCARGARDOCUMENTOGESTORDOCUMENTALALTERNO</c>). Retorna el
    /// contenido en Base64 si la respuesta contiene <c>GetFileFianzasResult</c>, o <c>null</c> en
    /// cualquier otro caso.
    /// </summary>
    Task<string?> DescargarDocumentoAlternoAsync(string url, string token, string trama, CancellationToken cancellationToken = default);
}
