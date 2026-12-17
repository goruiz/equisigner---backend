using Equisigner.Core.Excepciones;
using Equisigner.Core.Seguridad;
using Equisigner.Core.Utilitarios;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.Grupos.QuitarEntidadDeGrupo;

/// <summary>
/// Desactiva (baja lógica) la asignación de una entidad a un grupo. La fila se conserva con <c>ConexionActiva = false</c>.
/// Es idempotente si ya estaba desactivada; lanza <see cref="NotFoundAppException"/> si nunca estuvo asignada.
/// </summary>
public class QuitarEntidadDeGrupoManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    FluentValidation.IValidator<GrupoEntidadSolicitudDto> validador,
    IUsuarioActual usuarioActual)
{
    public async Task EjecutarAsync(GrupoEntidadSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultado = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
        var grupo = await ReglasGrupo.ObtenerGrupoAsync(db, solicitud.GrupoId, cancellationToken);
        var entidad = await ReglasGrupo.ObtenerEntidadPorIdPublicoAsync(db, solicitud.EntidadId, cancellationToken);

        var asignacion = await db.GruposEntidad.FirstOrDefaultAsync(a => a.GrupoId == grupo.Id && a.EntidadId == entidad.Id, cancellationToken)
            ?? throw new NotFoundAppException("La entidad no está asignada al grupo.");

        if (!asignacion.ConexionActiva)
            return;

        asignacion.ConexionActiva = false;
        asignacion.FechaModificacion = FechaEcuador.Ahora;
        asignacion.ModificadoPor = usuarioActual.ObtenerId();
        await db.SaveChangesAsync(cancellationToken);
    }
}
