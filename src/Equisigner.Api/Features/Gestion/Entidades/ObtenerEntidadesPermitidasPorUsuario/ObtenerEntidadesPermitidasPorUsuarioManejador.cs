using Equisigner.Features.Gestion.Dominio;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.Entidades.ObtenerEntidadesPermitidasPorUsuario;

/// <summary>Identificación del usuario no administrador que consulta solicitudes (los filtros de seguridad del frontend).</summary>
public class EntidadesPermitidasSolicitudDto
{
    public int? UsuarioId { get; set; }
    public string Email { get; set; }
}

/// <summary>
/// Calcula las entidades de firma cuyas solicitudes puede ver un usuario no administrador: las de los grupos
/// activos y no eliminados a los que está asignado con conexión activa, siempre que la entidad esté asignada a ese grupo con
/// conexión activa. Devuelve <c>null</c> (sin restricción) si no se informa ningún filtro o si el usuario es administrador;
/// una lista vacía si el usuario no existe, está inactivo/eliminado o no coincide id y correo.
/// </summary>
public class ObtenerEntidadesPermitidasPorUsuarioManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<IReadOnlyCollection<Guid>> EjecutarAsync(EntidadesPermitidasSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var email = string.IsNullOrWhiteSpace(solicitud.Email) ? null : solicitud.Email.Trim().ToLower();
        if (solicitud.UsuarioId is null && email is null)
            return null;

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        var consultaUsuario = db.UsuariosEntidad.AsNoTracking().Where(u => !u.EsEliminado && u.EstaActivo);
        if (solicitud.UsuarioId is { } id)
            consultaUsuario = consultaUsuario.Where(u => u.Id == id);
        if (email is not null)
            consultaUsuario = consultaUsuario.Where(u => u.Email.ToLower() == email);

        var usuario = await consultaUsuario
            .Select(u => new { u.Id, u.PermisoVisualizacion.Descripcion })
            .FirstOrDefaultAsync(cancellationToken);

        if (usuario is null)
            return [];

        if (usuario.Descripcion == PermisoVisualizacion.DescripcionAdministrador)
            return null;

        return await db.GruposUsuarioEntidad.AsNoTracking()
            .Where(gu => gu.UsuarioEntidadId == usuario.Id && gu.ConexionActiva
                         && gu.Grupo.EstaActivo && !gu.Grupo.EsEliminado)
            .SelectMany(gu => db.GruposEntidad
                .Where(ge => ge.GrupoId == gu.GrupoId && ge.ConexionActiva && !ge.Entidad.EsEliminado)
                .Select(ge => ge.EntidadId))
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
