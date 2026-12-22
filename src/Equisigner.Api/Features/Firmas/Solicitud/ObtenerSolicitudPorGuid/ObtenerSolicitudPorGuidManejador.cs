using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Excepciones;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;
using Equisigner.Infrastructure.AlmacenDocumentos;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;

/// <summary>
/// Devuelve el detalle completo de una solicitud de firma por su Id: datos con estado y entidad, y documentos con su contenido.
/// Lanza <see cref="NotFoundAppException"/> si no existe.
/// </summary>
public class ObtenerSolicitudPorGuidManejador(IFabricaContextoBaseDatos fabricaContexto, IAlmacenDocumentos almacenDocumentos)
{
    public async Task<ObtenerSolicitudPorGuidRespuestaDto> EjecutarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var solicitud = await dbContext.Solicitudes
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(BuscarSolicitudUnicaSinDocumentoManejador.Proyeccion)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundAppException("No se encontró la solicitud con el código indicado.");

        var documentos = await dbContext.Documentos
            .AsNoTracking()
            .Where(d => d.SolicitudId == id)
            .ToListAsync(cancellationToken);

        var detalle = new List<SolicitudDocumentoDetalleDto>(documentos.Count);
        foreach (var d in documentos)
        {
            var contenido = await d.LeerContenidoAsync(almacenDocumentos, cancellationToken);
            detalle.Add(new SolicitudDocumentoDetalleDto
            {
                Id = d.Id,
                Nombre = d.Nombre,
                Extension = d.Extension,
                Tipo = d.Tipo,
                Base64 = contenido is null ? null : Convert.ToBase64String(contenido)
            });
        }

        return new ObtenerSolicitudPorGuidRespuestaDto { Solicitud = solicitud, Documentos = detalle };
    }
}
