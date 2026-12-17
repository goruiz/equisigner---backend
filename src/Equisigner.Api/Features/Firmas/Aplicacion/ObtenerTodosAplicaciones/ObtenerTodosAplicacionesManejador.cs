using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Aplicacion.ObtenerTodosAplicaciones;

/// <summary>Retorna el catálogo completo de aplicaciones (Equisigner), excluyendo eliminadas lógicamente.</summary>
public class ObtenerTodosAplicacionesManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<IEnumerable<ObtenerTodosAplicacionesRespuestaDto>> EjecutarAsync()
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        return await dbContext.Aplicaciones
            .AsNoTracking()
            .Where(a => !a.EsEliminado)
            .Select(a => new ObtenerTodosAplicacionesRespuestaDto
            {
                Id = a.Id,
                Descripcion = a.Descripcion,
                UrlRedireccion = a.UrlRedireccion,
                Metodos = a.Metodos,
                Activo = a.Activo
            })
            .ToListAsync();
    }
}
