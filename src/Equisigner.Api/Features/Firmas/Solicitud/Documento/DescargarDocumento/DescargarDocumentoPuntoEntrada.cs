namespace Equisigner.Features.Firmas.Solicitud.Documento.DescargarDocumento;

/// <summary>GET /api/equisigner/documento/{id}/descargar — Descarga el binario de un Documento.</summary>
public static class DescargarDocumentoPuntoEntrada
{
    public static RouteGroupBuilder MapDescargarDocumentoPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/{id:guid}/descargar", async (Guid id, DescargarDocumentoManejador manejador) =>
        {
            var (contenido, nombre, extension) = await manejador.EjecutarAsync(id);
            if (contenido == null)
            {
                return Results.NotFound();
            }

            var nombreArchivo = string.IsNullOrWhiteSpace(extension) || nombre!.EndsWith(extension, StringComparison.OrdinalIgnoreCase)
                ? nombre
                : $"{nombre}.{extension}";

            return Results.File(contenido, "application/octet-stream", nombreArchivo);
        })
            .WithName("DescargarDocumento")
            .WithSummary("Descarga el binario de un Documento.")
            .Produces(200)
            .Produces(404);

        return grupo;
    }
}
