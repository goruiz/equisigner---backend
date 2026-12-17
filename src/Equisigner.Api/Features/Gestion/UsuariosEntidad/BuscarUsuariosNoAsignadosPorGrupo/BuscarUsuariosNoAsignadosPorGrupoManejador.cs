using Equisigner.Core.Excepciones;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.UsuariosEntidad.BuscarUsuariosNoAsignadosPorGrupo;

/// <summary>Usuario disponible para asignar a un grupo.</summary>
public class UsuarioNoAsignadoRespuestaDto
{
    public int Id { get; set; }
    public string Nombres { get; set; }
    public string Apellidos { get; set; }
    public string Email { get; set; }
}

/// <summary>
/// Usuarios activos y no eliminados que no tienen ninguna asignación (ni siquiera desactivada) al grupo. Los que tienen una
/// asignación desactivada aparecen en <c>BuscarUsuariosPorGrupo</c> con <c>ConexionActiva = false</c> y se reactivan desde allí.
/// </summary>
public class BuscarUsuariosNoAsignadosPorGrupoManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<List<UsuarioNoAsignadoRespuestaDto>> EjecutarAsync(int grupoId, CancellationToken cancellationToken = default)
    {
        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        if (!await db.Grupos.AnyAsync(g => g.Id == grupoId && !g.EsEliminado, cancellationToken))
            throw new NotFoundAppException($"No existe el grupo con id {grupoId}.");

        return await db.UsuariosEntidad.AsNoTracking()
            .Where(u => !u.EsEliminado && u.EstaActivo
                        && !db.GruposUsuarioEntidad.Any(a => a.GrupoId == grupoId && a.UsuarioEntidadId == u.Id))
            .OrderBy(u => u.Apellidos).ThenBy(u => u.Nombres).ThenBy(u => u.Id)
            .Select(u => new UsuarioNoAsignadoRespuestaDto { Id = u.Id, Nombres = u.Nombres, Apellidos = u.Apellidos, Email = u.Email })
            .ToListAsync(cancellationToken);
    }
}
