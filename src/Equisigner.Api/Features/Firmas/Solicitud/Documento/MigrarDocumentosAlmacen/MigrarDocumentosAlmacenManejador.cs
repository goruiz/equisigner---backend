using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.Documento.MigrarDocumentosAlmacen;

/// <summary>
/// Migra por lotes los documentos con contenido en la columna Base64 hacia el almacen de archivos.
/// Es idempotente y reanudable: solo procesa documentos con Base64 y sin RutaArchivo, verifica el
/// hash del archivo escrito y recien entonces limpia la columna Base64.
/// </summary>
public class MigrarDocumentosAlmacenManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IAlmacenDocumentos almacenDocumentos,
    ILogger<MigrarDocumentosAlmacenManejador> logger)
{
    public async Task<MigrarDocumentosAlmacenRespuestaDto> EjecutarAsync(int tamanoLote, CancellationToken cancellationToken = default)
    {
        tamanoLote = Math.Clamp(tamanoLote, 1, 200);

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var ids = await dbContext.Documentos
            .AsNoTracking()
            .Where(d => d.Base64 != null && d.RutaArchivo == null)
            .OrderBy(d => d.FechaCreacion)
            .Select(d => d.Id)
            .Take(tamanoLote)
            .ToListAsync(cancellationToken);

        var migrados = 0;
        var fallidos = 0;

        foreach (var id in ids)
        {
            string? ruta = null;
            try
            {
                var documento = await dbContext.Documentos.FirstAsync(d => d.Id == id, cancellationToken);
                if (documento.Base64 is null || documento.RutaArchivo is not null)
                    continue;

                var contenido = documento.Base64;
                var solicitudId = documento.SolicitudId ?? documento.SolicitudDetalleId ?? documento.Id;
                ruta = await documento.GuardarContenidoAsync(almacenDocumentos, solicitudId, contenido, cancellationToken);

                var leido = await almacenDocumentos.LeerAsync(ruta, cancellationToken);
                if (!leido.AsSpan().SequenceEqual(contenido))
                    throw new InvalidOperationException("La verificacion del archivo escrito no coincide con el contenido original.");

                documento.FechaModificacion = FechaEcuador.Ahora;
                await dbContext.SaveChangesAsync(cancellationToken);
                migrados++;
            }
            catch (Exception ex)
            {
                fallidos++;
                logger.LogError(ex, "Error al migrar el documento {DocumentoId} al almacen.", id);
                dbContext.ChangeTracker.Clear();
                if (ruta is not null)
                    await almacenDocumentos.EliminarSilenciosoAsync([ruta]);
            }
        }

        var pendientes = await dbContext.Documentos
            .AsNoTracking()
            .CountAsync(d => d.Base64 != null && d.RutaArchivo == null, cancellationToken);

        return new MigrarDocumentosAlmacenRespuestaDto
        {
            Migrados = migrados,
            Fallidos = fallidos,
            Pendientes = pendientes
        };
    }
}
