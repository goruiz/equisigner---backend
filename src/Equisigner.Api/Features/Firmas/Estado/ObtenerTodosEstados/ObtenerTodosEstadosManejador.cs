using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Estado.ObtenerTodosEstados;

/// <summary>Retorna el catálogo completo de estados (Equisigner), excluyendo eliminados lógicamente.</summary>
public class ObtenerTodosEstadosManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<IEnumerable<ObtenerTodosEstadosRespuestaDto>> EjecutarAsync()
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        return await dbContext.Estados
            .AsNoTracking()
            .Where(e => !e.EsEliminado)
            .Select(e => new ObtenerTodosEstadosRespuestaDto
            {
                Id = e.Id,
                IdLegacy = e.IdLegacy,
                Descripcion = e.Descripcion,
                Activo = e.Activo
            })
            .ToListAsync();
    }
}
