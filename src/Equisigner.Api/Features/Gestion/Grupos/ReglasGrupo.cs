using Equisigner.Core.Excepciones;
using Equisigner.Features.Firmas.Entidad;
using Equisigner.Features.Gestion.Dominio;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.Grupos;

/// <summary>Búsquedas y validaciones de existencia compartidas por los casos de uso de grupos y asignaciones.</summary>
public static class ReglasGrupo
{
    /// <summary>Obtiene (con seguimiento) un grupo no eliminado o lanza <see cref="NotFoundAppException"/>.</summary>
    public static async Task<Grupo> ObtenerGrupoAsync(BddEquisignerContext db, int grupoId, CancellationToken cancellationToken)
    {
        if (grupoId <= 0)
            throw new ValidacionAppException("El campo grupoId es obligatorio.");

        return await db.Grupos.FirstOrDefaultAsync(g => g.Id == grupoId && !g.EsEliminado, cancellationToken)
            ?? throw new NotFoundAppException($"No existe el grupo con id {grupoId}.");
    }

    /// <summary>
    /// Resuelve una entidad de firma por su identificador numérico público (<c>IdLegacy</c>), que es el que usa el frontend.
    /// </summary>
    public static async Task<EntidadFirmaEntidad> ObtenerEntidadPorIdPublicoAsync(BddEquisignerContext db, long entidadId, CancellationToken cancellationToken)
    {
        if (entidadId <= 0)
            throw new ValidacionAppException("El campo entidadId es obligatorio.");

        return await db.EntidadesFirma.AsNoTracking().FirstOrDefaultAsync(e => !e.EsEliminado && e.IdLegacy == entidadId, cancellationToken)
            ?? throw new NotFoundAppException($"No existe la entidad con id {entidadId}.");
    }

    /// <summary>Obtiene un usuario no eliminado o lanza <see cref="NotFoundAppException"/>.</summary>
    public static async Task<UsuarioEntidad> ObtenerUsuarioAsync(BddEquisignerContext db, int usuarioId, CancellationToken cancellationToken)
    {
        if (usuarioId <= 0)
            throw new ValidacionAppException("El campo entidadUsuarioId es obligatorio.");

        return await db.UsuariosEntidad.AsNoTracking().FirstOrDefaultAsync(u => u.Id == usuarioId && !u.EsEliminado, cancellationToken)
            ?? throw new NotFoundAppException($"No existe el usuario con id {usuarioId}.");
    }
}
