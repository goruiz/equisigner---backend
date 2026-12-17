using Equisigner.Core.Excepciones;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.Entidades.BuscarEntidadesPorGrupo;

/// <summary>Entidad asignada a un grupo (activa o desactivadamente). <c>EntidadId</c> es el id público numérico (<c>IdLegacy</c>).</summary>
public class EntidadDeGrupoRespuestaDto
{
    public long EntidadId { get; set; }
    public string Descripcion { get; set; }
    public bool ConexionActiva { get; set; }
}

/// <summary>Entidades asignadas a un grupo, incluyendo las asignaciones desactivadas. Ordenadas por descripción.</summary>
public class BuscarEntidadesPorGrupoManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<List<EntidadDeGrupoRespuestaDto>> EjecutarAsync(int grupoId, CancellationToken cancellationToken = default)
    {
        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        if (!await db.Grupos.AnyAsync(g => g.Id == grupoId && !g.EsEliminado, cancellationToken))
            throw new NotFoundAppException($"No existe el grupo con id {grupoId}.");

        return await db.GruposEntidad.AsNoTracking()
            .Where(a => a.GrupoId == grupoId && !a.Entidad.EsEliminado)
            .OrderBy(a => a.Entidad.Descripcion).ThenBy(a => a.Id)
            .Select(a => new EntidadDeGrupoRespuestaDto
            {
                EntidadId = a.Entidad.IdLegacy ?? 0,
                Descripcion = a.Entidad.Descripcion,
                ConexionActiva = a.ConexionActiva
            })
            .ToListAsync(cancellationToken);
    }
}
