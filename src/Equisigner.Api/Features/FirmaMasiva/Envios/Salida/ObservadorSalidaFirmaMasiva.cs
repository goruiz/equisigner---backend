using Microsoft.EntityFrameworkCore;
using Equisigner.Features.FirmaMasiva.Configuracion;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.FirmaMasiva.Envios.Salida;

/// <summary>
/// Copia a la carpeta OUT del tipo de documento el PDF firmado de una fila de Firma Masiva, cuando EquiSigner
/// notifica la firma (equivalente al legacy RespuestaFirmaDocumentos.guardarPDFenCarpeta). Es idempotente:
/// una fila ya copiada no se vuelve a copiar. Sus errores se propagan al manejador de firma, que solo los registra.
/// </summary>
public sealed class ObservadorSalidaFirmaMasiva(
    IFabricaContextoBaseDatos fabricaContexto,
    IConfiguracionFirmaMasiva configuracionFirmaMasiva,
    IAlmacenDocumentos almacenDocumentos,
    ILogger<ObservadorSalidaFirmaMasiva> logger)
    : IObservadorSolicitudFirmada
{
    private const string SufijoFirmado = "_signed";

    public async Task SolicitudFirmadaAsync(SolicitudFirmadaEvento evento, CancellationToken cancellationToken)
    {
        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        var detalles = await db.LotesFirmaMasivaDetalle
            .Include(detalle => detalle.Lote)
            .Where(detalle => detalle.SolicitudId == evento.SolicitudOriginalId && !detalle.Lote!.EsEliminado)
            .OrderByDescending(detalle => detalle.FechaCreacion)
            .ToListAsync(cancellationToken);

        // Caso normal de cualquier firma que no es de Firma Masiva.
        if (detalles.Count == 0)
        {
            logger.LogDebug("La Solicitud {SolicitudId} no pertenece a ningún lote de Firma Masiva.", evento.SolicitudOriginalId);
            return;
        }

        if (detalles.Count > 1)
        {
            logger.LogWarning(
                "La Solicitud {SolicitudId} está en {Cantidad} filas de lotes de Firma Masiva; se usa la más reciente.",
                evento.SolicitudOriginalId, detalles.Count);
        }

        var detalle = detalles[0];
        var lote = detalle.Lote!;
        if (detalle.CopiadoSalida)
        {
            if (evento.EsReintento)
            {
                logger.LogInformation(
                    "El PDF firmado de la fila {FilaExcel} del lote {LoteId} (Solicitud {SolicitudId}) ya estaba copiado en la carpeta de salida.",
                    detalle.FilaExcel, lote.Id, evento.SolicitudOriginalId);
            }
            return;
        }

        var carpetaSalida = await configuracionFirmaMasiva.ObtenerCarpetaSalidaAsync(lote.EntidadId);
        if (carpetaSalida is null)
            return;

        var documentos = await db.Documentos
            .AsNoTracking()
            .Where(documento => documento.SolicitudId == evento.SolicitudFirmadaId)
            .OrderBy(documento => documento.FechaCreacion)
            .ToListAsync(cancellationToken);
        if (documentos.Count == 0)
        {
            logger.LogWarning(
                "La Solicitud firmada {SolicitudFirmadaId} (lote {LoteId}, fila {FilaExcel}) no tiene documentos; no se copia a la carpeta de salida.",
                evento.SolicitudFirmadaId, lote.Id, detalle.FilaExcel);
            return;
        }

        var contenidos = new List<byte[]>(documentos.Count);
        foreach (var documento in documentos)
        {
            var contenido = await documento.LeerContenidoAsync(almacenDocumentos, cancellationToken);
            if (contenido is null || contenido.Length == 0)
            {
                logger.LogWarning(
                    "El documento {DocumentoId} de la Solicitud firmada {SolicitudFirmadaId} (lote {LoteId}, fila {FilaExcel}) está vacío; no se copia a la carpeta de salida.",
                    documento.Id, evento.SolicitudFirmadaId, lote.Id, detalle.FilaExcel);
                return;
            }
            contenidos.Add(contenido);
        }

        var destinos = new List<string>(contenidos.Count);
        for (var indice = 0; indice < contenidos.Count; indice++)
        {
            var destino = Path.Combine(carpetaSalida, ObtenerNombreArchivo(detalle.ArchivoPdf, indice));
            await EscribirAtomicoAsync(destino, contenidos[indice], cancellationToken);
            destinos.Add(destino);
        }

        var ahora = FechaEcuador.Ahora;
        detalle.CopiadoSalida = true;
        detalle.FechaCopiadoSalida = ahora;
        detalle.FechaModificacion = ahora;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "PDF firmado del lote {LoteId}, fila {FilaExcel} (Solicitud {SolicitudId}) copiado en {Destinos}.",
            lote.Id, detalle.FilaExcel, evento.SolicitudOriginalId, string.Join(", ", destinos));
    }

    /// <summary>
    /// Nombre del PDF original (sin carpeta) con el sufijo _signed antes de la extensión: 1050258431.pdf →
    /// 1050258431_signed.pdf. Si hay varios documentos firmados, desde el segundo se agrega el número:
    /// 1050258431_signed_2.pdf, 1050258431_signed_3.pdf… Conserva la extensión original (o usa .pdf si no tiene)
    /// y no duplica el sufijo si el nombre ya termina en _signed.
    /// </summary>
    internal static string ObtenerNombreArchivo(string archivoPdf, int indice)
    {
        var nombre = Path.GetFileName(archivoPdf);
        var extension = Path.GetExtension(nombre);
        var nombreBase = Path.GetFileNameWithoutExtension(nombre);
        if (!nombreBase.EndsWith(SufijoFirmado, StringComparison.OrdinalIgnoreCase))
            nombreBase += SufijoFirmado;

        var numero = indice == 0 ? string.Empty : $"_{indice + 1}";
        return $"{nombreBase}{numero}{(string.IsNullOrEmpty(extension) ? ".pdf" : extension)}";
    }

    /// <summary>
    /// Escribe primero un temporal en la misma carpeta y lo mueve sobre el destino (sobrescribe si ya existe),
    /// para que nunca quede un PDF a medio escribir con el nombre final.
    /// </summary>
    private async Task EscribirAtomicoAsync(string destino, byte[] contenido, CancellationToken cancellationToken)
    {
        var temporal = Path.Combine(
            Path.GetDirectoryName(destino)!,
            $"{Path.GetFileName(destino)}.{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllBytesAsync(temporal, contenido, cancellationToken);
            File.Move(temporal, destino, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporal))
            {
                try
                {
                    File.Delete(temporal);
                }
                catch (Exception excepcion) when (excepcion is IOException or UnauthorizedAccessException)
                {
                    logger.LogWarning(excepcion, "No se pudo borrar el temporal {Temporal}.", temporal);
                }
            }
        }
    }
}
