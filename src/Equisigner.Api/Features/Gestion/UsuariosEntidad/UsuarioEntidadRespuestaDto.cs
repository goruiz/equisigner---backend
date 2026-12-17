using Equisigner.Features.Gestion.Dominio;

namespace Equisigner.Features.Gestion.UsuariosEntidad;

/// <summary>Usuario del portal con su permiso de visualización.</summary>
public class UsuarioEntidadRespuestaDto
{
    public int Id { get; set; }
    public string Nombres { get; set; }
    public string Apellidos { get; set; }
    public string Email { get; set; }
    public int PermisoVisualizacionId { get; set; }
    public PermisoVisualizacionRespuestaDto PermisoVisualizacion { get; set; }
    public bool EstaActivo { get; set; }

    internal static UsuarioEntidadRespuestaDto Desde(UsuarioEntidad usuario, PermisoVisualizacion permiso) => new()
    {
        Id = usuario.Id,
        Nombres = usuario.Nombres,
        Apellidos = usuario.Apellidos,
        Email = usuario.Email,
        PermisoVisualizacionId = usuario.PermisoVisualizacionId,
        PermisoVisualizacion = new PermisoVisualizacionRespuestaDto { Id = permiso.Id, Descripcion = permiso.Descripcion },
        EstaActivo = usuario.EstaActivo
    };
}

/// <summary>Elemento del catálogo de permisos de visualización.</summary>
public class PermisoVisualizacionRespuestaDto
{
    public int Id { get; set; }
    public string Descripcion { get; set; }
}
