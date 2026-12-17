using Equisigner.Core.Excepciones;
using Equisigner.Features.Firmas.Solicitud.Documento.DescargarDocumento;
using Equisigner.Features.Firmas.Solicitud.Documento.ObtenerDocumentosPorSolicitud;

namespace Equisigner.Features.Gestion.Solicitudes.DescargarDocumentosSolicitud;

/// <summary>
/// PDFs (base64) de una solicitud, del más reciente al más antiguo. Reutiliza <see cref="ObtenerDocumentosPorSolicitudManejador"/> y
/// <see cref="DescargarDocumentoManejador"/>; los documentos cuyo contenido no se puede recuperar se omiten. Una solicitud inexistente o
/// sin documentos produce una lista vacía.
/// </summary>
public class DescargarDocumentosSolicitudManejador(
    ObtenerDocumentosPorSolicitudManejador obtenerDocumentos,
    DescargarDocumentoManejador descargarDocumento)
{
    public async Task<List<string>> EjecutarAsync(string guid)
    {
        if (!Guid.TryParse(guid, out var solicitudId))
            throw new ValidacionAppException("El parámetro guid no tiene un formato válido.");

        var resultado = new List<string>();
        foreach (var documento in await obtenerDocumentos.EjecutarAsync(solicitudId))
        {
            var (contenido, _, _) = await descargarDocumento.EjecutarAsync(documento.Id);
            if (contenido is { Length: > 0 })
                resultado.Add(Convert.ToBase64String(contenido));
        }

        return resultado;
    }
}
