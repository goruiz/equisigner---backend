using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;
using Equisigner.Features.Firmas.Solicitud.Documento.DescargarDocumento;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnica;

/// <summary>
/// Busca por <c>IdDependiente</c> la solicitud vigente y agrega sus documentos activos como lista de cadenas Base64
/// (reutiliza <see cref="BuscarSolicitudUnicaSinDocumentoManejador"/> y <see cref="DescargarDocumentoManejador"/>).
/// Lanza <c>NotFoundAppException</c> si no existe ninguna solicitud.
/// </summary>
public class BuscarSolicitudUnicaManejador(
    BuscarSolicitudUnicaSinDocumentoManejador manejadorSinDocumento,
    IFabricaContextoBaseDatos fabricaContexto,
    DescargarDocumentoManejador manejadorDescarga)
{
    public async Task<BuscarSolicitudUnicaRespuestaDto> EjecutarAsync(Guid guid, CancellationToken cancellationToken = default)
    {
        var solicitud = await manejadorSinDocumento.EjecutarAsync(guid, cancellationToken);

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var idsDocumentos = await dbContext.Documentos
            .AsNoTracking()
            .Where(d => d.SolicitudId == solicitud.Id && d.Activo)
            .OrderByDescending(d => d.FechaCreacion)
            .Select(d => d.Id)
            .ToListAsync(cancellationToken);

        var documentos = new List<string>();
        foreach (var id in idsDocumentos)
        {
            var (contenido, _, _) = await manejadorDescarga.EjecutarAsync(id);
            if (contenido is not null)
                documentos.Add(Convert.ToBase64String(contenido));
        }

        return new BuscarSolicitudUnicaRespuestaDto { Solicitud = solicitud, Documentos = documentos };
    }
}
