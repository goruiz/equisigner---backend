namespace Equisigner.Features.Gestion.Fachada;

// DTO de transporte de la fachada /Gestion. Reproducen exactamente el contrato del frontend, incluido el typo
// "descipcion" de los catálogos (sin la segunda "r"). Se serializan en camelCase y con los nulos explícitos.

/// <summary>Envoltura estándar <c>{ datos, codigo, mensaje }</c>.</summary>
public sealed record EnvolturaGestion<T>(T Datos, int Codigo, string Mensaje);

/// <summary>Resultado paginado <c>{ total, page, pageSize, data }</c>.</summary>
public sealed record PaginaGestion<T>(int Total, int Page, int PageSize, IReadOnlyList<T> Data);

/// <summary>Elemento de catálogo con el typo del contrato.</summary>
public sealed record CatalogoContrato(long Id, string Descipcion);

// ---- Peticiones ----

public sealed class SolicitudFiltrosContrato
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string Identificacion { get; set; }
    public string SolicitudId { get; set; }
    public long? EstadoId { get; set; }
    public long? EntidadId { get; set; }
    public long? TipoId { get; set; }
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public int? UsuarioEntidadId { get; set; }
    public string UsuarioEntidadEmail { get; set; }
}

public sealed class UsuarioFiltrosContrato
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string Nombres { get; set; }
    public string Apellidos { get; set; }
    public string Email { get; set; }
    public bool? EstaActivo { get; set; }
}

public sealed class GrupoFiltrosContrato
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string NombreGrupo { get; set; }
    public bool? EstaActivo { get; set; }
}

public sealed class UsuarioCrearContrato
{
    public string Nombres { get; set; }
    public string Apellidos { get; set; }
    public string Email { get; set; }
    public int PermisoVisualizacionId { get; set; }
    public bool EstaActivo { get; set; } = true;
}

public sealed class UsuarioActualizarContrato
{
    public int Id { get; set; }
    public string Nombres { get; set; }
    public string Apellidos { get; set; }
    public string Email { get; set; }
    public int? PermisoVisualizacionId { get; set; }
    public bool? EstaActivo { get; set; }
}

public sealed class GrupoCrearContrato
{
    public string NombreGrupo { get; set; }
}

public sealed class GrupoActualizarContrato
{
    public int Id { get; set; }
    public string NombreGrupo { get; set; }
    public bool EstaActivo { get; set; }
}

public sealed class GrupoEntidadContrato
{
    public int GrupoId { get; set; }
    public long EntidadId { get; set; }
}

public sealed class GrupoUsuarioContrato
{
    public int GrupoId { get; set; }
    public int EntidadUsuarioId { get; set; }
}

// ---- Respuestas ----

public sealed record SolicitudDetalleContrato(string Id, int Orden, string Email, CatalogoContrato Estado);

public sealed record SolicitudContrato(
    string Id, string Codigo, string Identificacion, string Celular, string Email, string Usuario,
    DateTime FechaIngreso, DateTime FechaVigencia, int IngresoGestorDocumental, string SignUuid, string DocId,
    string UrlFirma, string MotivoRechazo, int SolicitudValida,
    CatalogoContrato Estado, CatalogoContrato Entidad, CatalogoContrato Tipo,
    IReadOnlyList<SolicitudDetalleContrato> Detalles);

public sealed record SolicitudItemContrato(string SolicitudId, SolicitudContrato Solicitud);

public sealed record SolicitudBasicaDetalleContrato(
    string Id, CatalogoContrato Estado, CatalogoContrato Entidad, string Email, string Celular,
    DateTime? FechaIngreso, string UrlFirma, IReadOnlyDictionary<string, string> Parametros);

public sealed record SolicitudBasicaContrato(string SolicitudId, SolicitudBasicaDetalleContrato Solicitud);

public sealed record PermisoContrato(int Id, string Descripcion);

public sealed record PermisosUsuarioContrato(int UsuarioId, string Email, PermisoContrato Permiso);

public sealed record UsuarioEntidadContrato(
    int Id, string Nombres, string Apellidos, string Email, int PermisoVisualizacionId,
    PermisoContrato PermisoVisualizacion, bool EstaActivo);

public sealed record UsuarioDeGrupoContrato(int UsuarioId, string Nombres, string Apellidos, string Email, bool ConexionActiva);

public sealed record UsuarioNoAsignadoContrato(int Id, string Nombres, string Apellidos, string Email);

public sealed record GrupoContrato(int Id, string NombreGrupo, bool EstaActivo);

/// <summary><c>Grupo/GetById</c> anida el grupo en <c>datos.grupo</c>.</summary>
public sealed record GrupoDetalleContrato(GrupoContrato Grupo);

/// <summary>Nótese que aquí la propiedad es <c>descripcion</c> (bien escrita), a diferencia de los catálogos.</summary>
public sealed record EntidadDeGrupoContrato(long EntidadId, string Descripcion, bool ConexionActiva);
