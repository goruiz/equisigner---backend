using Equisigner.Core.Excepciones;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.UsuariosEntidad.BuscarUsuariosPorGrupo;

/// <summary>Usuario asignado a un grupo (activa o desactivadamente).</summary>
public class UsuarioDeGrupoRespuestaDto
{
    public int UsuarioId { get; set; }
    public string Nombres { get; set; }
    public string Apellidos { get; set; }
    public string Email { get; set; }
    public bool ConexionActiva { get; set; }
}

/// <summary>Usuarios asignados a un grupo (incluye las asignaciones desactivadas), excluyendo usuarios eliminados.</summary>
public class BuscarUsuariosPorGrupoManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<List<UsuarioDeGrupoRespuestaDto>> EjecutarAsync(int grupoId, CancellationToken cancellationToken = default)
    {
        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        if (!await db.Grupos.AnyAsync(g => g.Id == grupoId && !g.EsEliminado, cancellationToken))
            throw new NotFoundAppException($"No existe el grupo con id {grupoId}.");

        return await db.GruposUsuarioEntidad.AsNoTracking()
            .Where(a => a.GrupoId == grupoId && !a.UsuarioEntidad.EsEliminado)
            .OrderBy(a => a.UsuarioEntidad.Apellidos).ThenBy(a => a.UsuarioEntidad.Nombres).ThenBy(a => a.UsuarioEntidadId)
            .Select(a => new UsuarioDeGrupoRespuestaDto
            {
                UsuarioId = a.UsuarioEntidadId,
                Nombres = a.UsuarioEntidad.Nombres,
                Apellidos = a.UsuarioEntidad.Apellidos,
                Email = a.UsuarioEntidad.Email,
                ConexionActiva = a.ConexionActiva
            })
            .ToListAsync(cancellationToken);
    }
}
