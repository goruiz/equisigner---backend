using Equisigner.Core.Excepciones;
using Equisigner.Core.Seguridad;
using Equisigner.Core.Utilitarios;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.Grupos.QuitarUsuarioDeGrupo;

/// <summary>
/// Desactiva (baja lógica) la asignación de un usuario a un grupo. La fila se conserva con <c>ConexionActiva = false</c>.
/// Es idempotente si ya estaba desactivada; lanza <see cref="NotFoundAppException"/> si nunca estuvo asignada.
/// </summary>
public class QuitarUsuarioDeGrupoManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    FluentValidation.IValidator<GrupoUsuarioSolicitudDto> validador,
    IUsuarioActual usuarioActual)
{
    public async Task EjecutarAsync(GrupoUsuarioSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultado = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
        var grupo = await ReglasGrupo.ObtenerGrupoAsync(db, solicitud.GrupoId, cancellationToken);
        var usuario = await ReglasGrupo.ObtenerUsuarioAsync(db, solicitud.EntidadUsuarioId, cancellationToken);

        var asignacion = await db.GruposUsuarioEntidad.FirstOrDefaultAsync(a => a.GrupoId == grupo.Id && a.UsuarioEntidadId == usuario.Id, cancellationToken)
            ?? throw new NotFoundAppException("El usuario no está asignado al grupo.");

        if (!asignacion.ConexionActiva)
            return;

        asignacion.ConexionActiva = false;
        asignacion.FechaModificacion = FechaEcuador.Ahora;
        asignacion.ModificadoPor = usuarioActual.ObtenerId();
        await db.SaveChangesAsync(cancellationToken);
    }
}
