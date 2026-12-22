using Equisigner.Core.Excepciones;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.Entidades.BuscarEntidadesNoAsignadasPorGrupo;

/// <summary>Entidad disponible para asignar a un grupo.</summary>
public class EntidadNoAsignadaRespuestaDto
{
    public Guid Id { get; set; }
    public string Descripcion { get; set; }
}

/// <summary>
/// Entidades de firma no eliminadas que no tienen ninguna asignación al grupo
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
            .Where(e => !e.EsEliminado && !db.GruposEntidad.Any(a => a.GrupoId == grupoId && a.EntidadId == e.Id))
            .OrderBy(e => e.Descripcion).ThenBy(e => e.Id)
            .Select(e => new EntidadNoAsignadaRespuestaDto { Id = e.Id, Descripcion = e.Descripcion })
            .ToListAsync(cancellationToken);
    }
}
