using Equisigner.Features.Firmas.Solicitud.Documento;

namespace Equisigner.Infrastructure.AlmacenDocumentos;

/// <summary>
/// Utilidades para guardar y leer el contenido de <see cref="DocumentoEntidad"/> con lectura dual
/// (archivo en carpeta compartida o columna Base64 legacy).
/// </summary>
public static class DocumentoAlmacenExtensiones
{
    /// <summary>
    /// Guarda el contenido en el almacen y completa RutaArchivo, Tamano y HashSha256 (Base64 queda en null).
    /// Devuelve la ruta relativa para compensar (eliminar) si la transaccion falla.
    /// </summary>
    public static async Task<string> GuardarContenidoAsync(this DocumentoEntidad documento, IAlmacenDocumentos almacen, Guid solicitudId, byte[] contenido, CancellationToken cancellationToken = default)
    {
        var resultado = await almacen.GuardarAsync(solicitudId, documento.Id, documento.Extension, contenido, cancellationToken);
        documento.RutaArchivo = resultado.RutaRelativa;
        documento.Tamano = resultado.Tamano;
        documento.HashSha256 = resultado.HashSha256;
        documento.Base64 = null;
        return resultado.RutaRelativa;
    }

    /// <summary>Lee el contenido desde el almacen (si tiene ruta) o desde la columna Base64.</summary>
    public static async Task<byte[]?> LeerContenidoAsync(this DocumentoEntidad documento, IAlmacenDocumentos almacen, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(documento.RutaArchivo))
            return await almacen.LeerAsync(documento.RutaArchivo, cancellationToken);
        return documento.Base64;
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
