using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Infrastructure.AlmacenDocumentos;

/// <summary>
/// Implementacion de <see cref="IAlmacenDocumentos"/> sobre una carpeta compartida (UNC o local).
/// Ruta relativa: <c>{yyyy}/{MM}/{SolicitudId}/{DocumentoId}{extension}</c>.
/// </summary>
public class AlmacenDocumentosCarpetaCompartida(IOptions<AlmacenDocumentosOpciones> opciones) : IAlmacenDocumentos
{
    private string RaizCompleta()
    {
        var raiz = opciones.Value.RutaRaiz;
        if (string.IsNullOrWhiteSpace(raiz))
            throw new InvalidOperationException("No se configuro 'AlmacenDocumentos:RutaRaiz'.");
        return Path.GetFullPath(raiz);
    }

    private string ResolverRuta(string rutaRelativa)
    {
        if (string.IsNullOrWhiteSpace(rutaRelativa)
            || rutaRelativa.StartsWith('/') || rutaRelativa.StartsWith('\\')
            || (rutaRelativa.Length >= 2 && char.IsAsciiLetter(rutaRelativa[0]) && rutaRelativa[1] == ':'))
            throw new InvalidOperationException("Ruta de documento invalida.");

        var rutaNormalizada = rutaRelativa.Replace('\\', Path.DirectorySeparatorChar)
            .Replace('/', Path.DirectorySeparatorChar);
        var raiz = RaizCompleta();
        var completa = Path.GetFullPath(Path.Combine(raiz, rutaNormalizada));
        var raizConSeparador = raiz.EndsWith(Path.DirectorySeparatorChar) ? raiz : raiz + Path.DirectorySeparatorChar;
        var comparacion = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!completa.StartsWith(raizConSeparador, comparacion))
            throw new InvalidOperationException("Ruta de documento invalida.");
        return completa;
    }

    public async Task<ResultadoAlmacenDocumento> GuardarAsync(Guid solicitudId, Guid documentoId, string extension, byte[] contenido, CancellationToken cancellationToken = default)
    {
        var extensionSegura = new string((extension ?? string.Empty).Where(c => char.IsLetterOrDigit(c) || c == '.').ToArray());
        if (extensionSegura.Length > 0 && extensionSegura[0] != '.')
            extensionSegura = "." + extensionSegura;

        var fecha = FechaEcuador.Ahora;
        var rutaRelativa = string.Join('/', fecha.ToString("yyyy"), fecha.ToString("MM"), solicitudId.ToString(), documentoId + extensionSegura);
        var rutaCompleta = ResolverRuta(rutaRelativa);

        Directory.CreateDirectory(Path.GetDirectoryName(rutaCompleta)!);

        var temporal = rutaCompleta + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllBytesAsync(temporal, contenido, cancellationToken);
            File.Move(temporal, rutaCompleta, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporal))
                File.Delete(temporal);
        }

        return new ResultadoAlmacenDocumento(rutaRelativa, contenido.LongLength, Convert.ToHexString(SHA256.HashData(contenido)));
    }

    public async Task<byte[]> LeerAsync(string rutaRelativa, CancellationToken cancellationToken = default)
        => await File.ReadAllBytesAsync(ResolverRuta(rutaRelativa), cancellationToken);

    public Task EliminarAsync(string rutaRelativa, CancellationToken cancellationToken = default)
    {
        var ruta = ResolverRuta(rutaRelativa);
        if (File.Exists(ruta))
            File.Delete(ruta);
        return Task.CompletedTask;
    }
}
