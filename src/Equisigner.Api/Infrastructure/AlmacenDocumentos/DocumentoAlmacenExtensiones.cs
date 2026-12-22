using Equisigner.Features.Firmas.Solicitud.Documento;

namespace Equisigner.Infrastructure.AlmacenDocumentos;

/// <summary>
/// Utilidades para guardar y leer el contenido de <see cref="DocumentoEntidad"/>
/// (archivo en el almacén de documentos).
/// </summary>
public static class DocumentoAlmacenExtensiones
{
    /// <summary>
    /// Guarda el contenido en el almacen y completa RutaArchivo, Tamano y HashSha256.
    /// Devuelve la ruta relativa para compensar (eliminar) si la transaccion falla.
    /// </summary>
    public static async Task<string> GuardarContenidoAsync(this DocumentoEntidad documento, IAlmacenDocumentos almacen, Guid solicitudId, byte[] contenido, CancellationToken cancellationToken = default)
    {
        var resultado = await almacen.GuardarAsync(solicitudId, documento.Id, documento.Extension, contenido, cancellationToken);
        documento.RutaArchivo = resultado.RutaRelativa;
        documento.Tamano = resultado.Tamano;
        documento.HashSha256 = resultado.HashSha256;
        return resultado.RutaRelativa;
    }

    /// <summary>Lee el contenido desde el almacen (null si el documento no tiene ruta).</summary>
    public static async Task<byte[]?> LeerContenidoAsync(this DocumentoEntidad documento, IAlmacenDocumentos almacen, CancellationToken cancellationToken = default)
    {
        return string.IsNullOrWhiteSpace(documento.RutaArchivo) ? null : await almacen.LeerAsync(documento.RutaArchivo, cancellationToken);
    }

    /// <summary>Elimina archivos ya escritos (compensacion ante fallo de transaccion), sin propagar errores.</summary>
    public static async Task EliminarSilenciosoAsync(this IAlmacenDocumentos almacen, IEnumerable<string> rutas)
    {
        foreach (var ruta in rutas)
        {
            try { await almacen.EliminarAsync(ruta); }
            catch { }
        }
    }
}
