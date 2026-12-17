using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.SolicitudDetalle.BuscarSolicitudDetalle;

/// <summary>Lista los firmantes (SolicitudDetalle) de una Solicitud, ordenados por Orden, equivalente al legacy "Buscar/Completo".</summary>
public class BuscarSolicitudDetalleManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<IEnumerable<BuscarSolicitudDetalleRespuestaDto>> EjecutarAsync(Guid solicitudId)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        return await dbContext.SolicitudesDetalle
            .AsNoTracking()
            .Include(sd => sd.Estado)
            .Where(sd => sd.SolicitudId == solicitudId)
            .OrderBy(sd => sd.Orden)
            .Select(sd => new BuscarSolicitudDetalleRespuestaDto
            {
                Id = sd.Id,
                EstadoId = sd.EstadoId,
                EstadoDescripcion = sd.Estado != null ? sd.Estado.Descripcion : null,
                Orden = sd.Orden,
                Identificacion = sd.Identificacion,
                Email = sd.Email,
                FechaIngreso = sd.FechaIngreso,
                FechaVigencia = sd.FechaVigencia
            })
            .ToListAsync();
    }
}
