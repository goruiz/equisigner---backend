using System.Net.Http.Headers;

namespace Equisigner.Features.Firmas.Solicitud.Crear.Infraestructura;

/// <inheritdoc cref="IHtmlToPdfClient"/>
public class HtmlToPdfClient(IHttpClientFactory httpClientFactory) : IHtmlToPdfClient
{
    public async Task<string> ConvertirAsync(string html, CancellationToken cancellationToken = default)
    {
        var httpClient = httpClientFactory.CreateClient("Gotenberg");

        using var contenido = new MultipartFormDataContent();
        var htmlBytes = System.Text.Encoding.UTF8.GetBytes(html);
        using var archivoContenido = new ByteArrayContent(htmlBytes);
        archivoContenido.Headers.ContentType = new MediaTypeHeaderValue("text/html");
        contenido.Add(archivoContenido, "files", "index.html");

        using var respuesta = await httpClient.PostAsync("/forms/chromium/convert/html", contenido, cancellationToken);
        respuesta.EnsureSuccessStatusCode();

        var pdfBytes = await respuesta.Content.ReadAsByteArrayAsync(cancellationToken);
        return Convert.ToBase64String(pdfBytes);
    }
}
