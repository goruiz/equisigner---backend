using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.Documento.ObtenerDocumentosPorSolicitud;

/// <summary>
/// Lista los documentos (solo metadatos, sin el binario Base64) asociados a una Solicitud,
/// (la descarga del binario se resuelve en el slice DescargarDocumento).
/// </summary>
public class ObtenerDocumentosPorSolicitudManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<IEnumerable<ObtenerDocumentosPorSolicitudRespuestaDto>> EjecutarAsync(Guid solicitudId)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        return await dbContext.Documentos
            .AsNoTracking()
            .Where(d => d.SolicitudId == solicitudId && d.Activo)
            .OrderByDescending(d => d.FechaCreacion)
            .Select(d => new ObtenerDocumentosPorSolicitudRespuestaDto
            {
                Id = d.Id,
                SolicitudId = d.SolicitudId,
                SolicitudDetalleId = d.SolicitudDetalleId,
                Nombre = d.Nombre,
                Extension = d.Extension,
                Tipo = d.Tipo,
                Activo = d.Activo,
                FechaCreacion = d.FechaCreacion
            })
            .ToListAsync();
    }
}
