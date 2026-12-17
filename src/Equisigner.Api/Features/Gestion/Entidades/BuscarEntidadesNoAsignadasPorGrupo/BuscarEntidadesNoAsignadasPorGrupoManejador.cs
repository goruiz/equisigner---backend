using Equisigner.Core.Excepciones;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.Entidades.BuscarEntidadesNoAsignadasPorGrupo;

/// <summary>Entidad disponible para asignar a un grupo. <c>Id</c> es el id público numérico (<c>IdLegacy</c>).</summary>
public class EntidadNoAsignadaRespuestaDto
{
    public long Id { get; set; }
    public string Descripcion { get; set; }
}

/// <summary>
/// Entidades de firma no eliminadas con identificador público (<c>IdLegacy</c>) que no tienen ninguna asignación al grupo
/// (las desactivadas se reactivan desde <c>BuscarEntidadesPorGrupo</c>).
/// </summary>
public class BuscarEntidadesNoAsignadasPorGrupoManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<List<EntidadNoAsignadaRespuestaDto>> EjecutarAsync(int grupoId, CancellationToken cancellationToken = default)
    {
        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        if (!await db.Grupos.AnyAsync(g => g.Id == grupoId && !g.EsEliminado, cancellationToken))
            throw new NotFoundAppException($"No existe el grupo con id {grupoId}.");

        return await db.EntidadesFirma.AsNoTracking()
            .Where(e => !e.EsEliminado && e.IdLegacy != null
                        && !db.GruposEntidad.Any(a => a.GrupoId == grupoId && a.EntidadId == e.Id))
            .OrderBy(e => e.Descripcion).ThenBy(e => e.IdLegacy)
            .Select(e => new EntidadNoAsignadaRespuestaDto { Id = e.IdLegacy.Value, Descripcion = e.Descripcion })
            .ToListAsync(cancellationToken);
    }
}
