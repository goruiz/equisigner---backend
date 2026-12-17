using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.UsuarioPortal.Menu.ObtenerTodos;

/// <summary>Retorna el catalogo completo de opciones de menu (Equisigner), excluyendo eliminadas logicamente.</summary>
public class ObtenerTodosMenusManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<IEnumerable<ObtenerTodosMenusRespuestaDto>> EjecutarAsync()
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        return await dbContext.Menus
            .AsNoTracking()
            .Where(m => !m.EsEliminado)
            .OrderBy(m => m.Orden)
            .Select(m => new ObtenerTodosMenusRespuestaDto
            {
                Id = m.Id,
                Acronimo = m.Acronimo,
                Descripcion = m.Descripcion,
                Icono = m.Icono,
                Ruta = m.Ruta,
                Orden = m.Orden
            })
            .ToListAsync();
    }
}
