using Equisigner.Core.Seguridad;
using Equisigner.Core.Utilitarios;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Gestion.Grupos.EliminarGrupo;

/// <summary>
/// Elimina lógicamente un grupo. Sus asignaciones se conservan pero dejan de conceder acceso a solicitudes
/// (las consultas de permisos solo consideran grupos no eliminados y activos).
/// </summary>
public class EliminarGrupoManejador(IFabricaContextoBaseDatos fabricaContexto, IUsuarioActual usuarioActual)
{
    public async Task EjecutarAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
        var grupo = await ReglasGrupo.ObtenerGrupoAsync(db, id, cancellationToken);

        grupo.EsEliminado = true;
        grupo.FechaEliminacion = FechaEcuador.Ahora;
        grupo.EliminadoPor = usuarioActual.ObtenerId();
        await db.SaveChangesAsync(cancellationToken);
    }
}
