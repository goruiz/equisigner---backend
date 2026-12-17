namespace Equisigner.Infrastructure.AlmacenDocumentos;

/// <summary>
/// Resultado de guardar un archivo en el almacen de documentos.
/// </summary>
/// <param name="RutaRelativa">Ruta relativa respecto a la raiz del almacen.</param>
/// <param name="Tamano">Tamano en bytes.</param>
/// <param name="HashSha256">Hash SHA-256 en hexadecimal.</param>
public record ResultadoAlmacenDocumento(string RutaRelativa, long Tamano, string HashSha256);

/// <summary>
/// Abstraccion para almacenar el contenido binario de los documentos fuera de la base de datos.
/// </summary>
public interface IAlmacenDocumentos
{
    /// <summary>Guarda el contenido y devuelve la ruta relativa, tamano y hash.</summary>
    Task<ResultadoAlmacenDocumento> GuardarAsync(Guid solicitudId, Guid documentoId, string extension, byte[] contenido, CancellationToken cancellationToken = default);

    /// <summary>Lee el contenido a partir de la ruta relativa.</summary>
    Task<byte[]> LeerAsync(string rutaRelativa, CancellationToken cancellationToken = default);

    /// <summary>Elimina el archivo si existe.</summary>
    Task EliminarAsync(string rutaRelativa, CancellationToken cancellationToken = default);
}
