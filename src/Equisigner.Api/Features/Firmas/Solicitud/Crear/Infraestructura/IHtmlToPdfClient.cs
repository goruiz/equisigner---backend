namespace Equisigner.Features.Firmas.Solicitud.Crear.Infraestructura;

/// <summary>
/// Contrato de infraestructura para convertir contenido HTML a PDF, equivalente al legacy
/// <c>Utilitarios/HtmlToPDF.cs::ConvertirInterno</c>. Se apoya en un servicio Gotenberg externo
/// (endpoint Chromium HTML-to-PDF).
/// </summary>
public interface IHtmlToPdfClient
{
    /// <summary>Convierte el HTML recibido a PDF y retorna el binario codificado en Base64.</summary>
    Task<string> ConvertirAsync(string html, CancellationToken cancellationToken = default);
}
