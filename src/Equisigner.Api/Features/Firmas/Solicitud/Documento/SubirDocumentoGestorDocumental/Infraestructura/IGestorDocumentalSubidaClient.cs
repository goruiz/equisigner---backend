namespace Equisigner.Features.Firmas.Solicitud.Documento.SubirDocumentoGestorDocumental.Infraestructura;

/// <summary>
/// Cliente de infraestructura para la subida de un Documento al Gestor Documental externo,
/// por REST. Se aisla la integracion externa del Manejador de negocio.
/// </summary>
public interface IGestorDocumentalSubidaClient
{
    /// <summary>
    /// Sube el documento vía el endpoint REST estandar del Gestor Documental
    /// (credencial <c>SUBIRDOCUMENTOGESTORDOCUMENTAL</c>). Retorna <c>true</c> si la respuesta
    /// es exitosa (<c>code == 200</c> y mensaje "Proceso de subida de archivo completado"),
    /// o <c>false</c> en cualquier otro caso.
    /// </summary>
    Task<(bool Exitoso, string? Mensaje)> SubirDocumentoAsync(string url, string token, string token2, string trama, CancellationToken cancellationToken = default);
}
