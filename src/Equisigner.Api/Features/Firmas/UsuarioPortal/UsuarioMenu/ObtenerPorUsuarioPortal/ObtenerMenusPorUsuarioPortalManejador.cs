using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.UsuarioPortal.UsuarioMenu.ObtenerPorUsuarioPortal;

/// <summary>Retorna los menus asignados (activos, no eliminados) a un usuario del portal, ordenados por Orden.</summary>
public class ObtenerMenusPorUsuarioPortalManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<IEnumerable<ObtenerMenusPorUsuarioPortalRespuestaDto>> EjecutarAsync(Guid usuarioPortalId)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        return await dbContext.UsuariosPortalMenu
            .AsNoTracking()
            .Where(um => um.UsuarioPortalId == usuarioPortalId && !um.EsEliminado && um.Activo)
            .Join(dbContext.Menus.AsNoTracking().Where(m => !m.EsEliminado),
                um => um.MenuId,
                m => m.Id,
                (um, m) => new ObtenerMenusPorUsuarioPortalRespuestaDto
                {
                    MenuId = m.Id,
                    Acronimo = m.Acronimo,
                    Descripcion = m.Descripcion,
                    Icono = m.Icono,
                    Ruta = m.Ruta,
                    Orden = m.Orden
                })
            .OrderBy(dto => dto.Orden)
            .ToListAsync();
    }
}
