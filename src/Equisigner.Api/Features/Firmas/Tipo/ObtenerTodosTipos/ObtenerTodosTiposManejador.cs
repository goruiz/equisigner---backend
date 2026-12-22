using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Tipo.ObtenerTodosTipos;

/// <summary>Retorna el catalogo completo de tipos (Equisigner), excluyendo eliminados logicamente.</summary>
public class ObtenerTodosTiposManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<IEnumerable<ObtenerTodosTiposRespuestaDto>> EjecutarAsync()
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        return await dbContext.Tipos
            .AsNoTracking()
            .Where(t => !t.EsEliminado)
            .Select(t => new ObtenerTodosTiposRespuestaDto
            {
                Id = t.Id,
                Codigo = t.Codigo,
                Descripcion = t.Descripcion,
                Activo = t.Activo
            })
            .ToListAsync();
    }
}
