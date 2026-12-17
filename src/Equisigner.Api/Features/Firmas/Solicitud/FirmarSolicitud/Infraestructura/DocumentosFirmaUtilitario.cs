using Equisigner.Features.Firmas.Solicitud.Documento;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;

/// <summary>Comprueba y carga los documentos antes de iniciar la firma externa.</summary>
public static class DocumentosFirmaUtilitario
{
    /// <summary>Lee todos los documentos y rechaza colecciones o contenidos vacios.</summary>
    public static async Task<Dictionary<Guid, byte[]>> LeerDocumentosAsync(
        IReadOnlyCollection<DocumentoEntidad> documentos,
        IAlmacenDocumentos almacen,
        CancellationToken cancellationToken = default)
    {
        if (documentos.Count == 0)
            throw new ReglaNegocioException("La solicitud no tiene documentos para firmar.");

        var contenidos = new Dictionary<Guid, byte[]>(documentos.Count);
        foreach (var documento in documentos)
        {
            var contenido = await documento.LeerContenidoAsync(almacen, cancellationToken);
            if (contenido is not { Length: > 0 })
                throw new ReglaNegocioException($"El documento '{documento.Id}' no tiene contenido para firmar.");

            contenidos.Add(documento.Id, contenido);
        }

        return contenidos;
    }
}
