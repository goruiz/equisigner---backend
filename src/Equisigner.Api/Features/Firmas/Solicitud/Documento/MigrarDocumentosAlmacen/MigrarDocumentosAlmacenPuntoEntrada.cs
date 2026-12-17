namespace Equisigner.Features.Firmas.Solicitud.Documento.MigrarDocumentosAlmacen;

/// <summary>POST /api/equisigner/documento/migrar-almacen — Migra un lote de documentos Base64 al almacen de archivos.</summary>
public static class MigrarDocumentosAlmacenPuntoEntrada
{
    public static RouteGroupBuilder MapMigrarDocumentosAlmacenPuntoEntrada(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/migrar-almacen", async (int? tamanoLote, MigrarDocumentosAlmacenManejador manejador, CancellationToken cancellationToken) =>
            Results.Ok(await manejador.EjecutarAsync(tamanoLote ?? 50, cancellationToken)))
            .WithName("MigrarDocumentosAlmacen")
            .WithSummary("Migra por lotes los documentos guardados en Base64 hacia la carpeta compartida.")
            .Produces<MigrarDocumentosAlmacenRespuestaDto>(200);

        return grupo;
    }
}
