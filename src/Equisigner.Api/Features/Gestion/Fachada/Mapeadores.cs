using Equisigner.Core.Utilitarios;
using Equisigner.Features.Firmas.Entidad.ObtenerTodosEntidades;
using Equisigner.Features.Firmas.Estado.ObtenerTodosEstados;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudes;
using Equisigner.Features.Firmas.Solicitud.BuscarSolicitudUnicaSinDocumento;
using Equisigner.Features.Gestion.Entidades.BuscarEntidadesNoAsignadasPorGrupo;
using Equisigner.Features.Gestion.Entidades.BuscarEntidadesPorGrupo;
using Equisigner.Features.Gestion.Grupos;
using Equisigner.Features.Gestion.Grupos.ActualizarGrupo;
using Equisigner.Features.Gestion.Grupos.BuscarGrupos;
using Equisigner.Features.Gestion.Grupos.CrearGrupo;
using Equisigner.Features.Gestion.Solicitudes.ConsultarSolicitudes;
using Equisigner.Features.Gestion.UsuariosEntidad;
using Equisigner.Features.Gestion.UsuariosEntidad.ActualizarUsuarioEntidad;
using Equisigner.Features.Gestion.UsuariosEntidad.BuscarUsuariosEntidad;
using Equisigner.Features.Gestion.UsuariosEntidad.BuscarUsuariosNoAsignadosPorGrupo;
using Equisigner.Features.Gestion.UsuariosEntidad.BuscarUsuariosPorGrupo;
using Equisigner.Features.Gestion.UsuariosEntidad.CrearUsuarioEntidad;
using Equisigner.Features.Gestion.UsuariosEntidad.ObtenerPermisosPorEmail;

namespace Equisigner.Features.Gestion.Fachada;

/// <summary>
/// Mapeadores entre los DTO de los casos de uso (Firmas y Gestión) y el contrato del frontend. No contienen lógica de negocio:
/// solo renombran, aplanan y rellenan los valores por defecto que el contrato exige (cadenas vacías, ceros).
/// </summary>
public static class Mapeadores
{
    // ---- Peticiones: contrato -> caso de uso ----

    public static ConsultarSolicitudesSolicitudDto Aplicar(this SolicitudFiltrosContrato c) => new()
    {
        Pagina = c.Page,
        TamanoPagina = c.PageSize,
        Identificacion = c.Identificacion,
        SolicitudId = c.SolicitudId,
        EstadoId = c.EstadoId,
        EntidadId = c.EntidadId,
        TipoId = c.TipoId,
        FechaInicio = c.FechaInicio,
        FechaFin = c.FechaFin,
        UsuarioEntidadId = c.UsuarioEntidadId,
        UsuarioEntidadEmail = c.UsuarioEntidadEmail
    };

    public static BuscarUsuariosEntidadSolicitudDto Aplicar(this UsuarioFiltrosContrato c) => new()
    {
        Pagina = c.Page, TamanoPagina = c.PageSize, Nombres = c.Nombres, Apellidos = c.Apellidos, Email = c.Email, EstaActivo = c.EstaActivo
    };

    public static BuscarGruposSolicitudDto Aplicar(this GrupoFiltrosContrato c) => new()
    {
        Pagina = c.Page, TamanoPagina = c.PageSize, NombreGrupo = c.NombreGrupo, EstaActivo = c.EstaActivo
    };

    public static CrearUsuarioEntidadSolicitudDto Aplicar(this UsuarioCrearContrato c) => new()
    {
        Nombres = c.Nombres, Apellidos = c.Apellidos, Email = c.Email, PermisoVisualizacionId = c.PermisoVisualizacionId, EstaActivo = c.EstaActivo
    };

    public static ActualizarUsuarioEntidadSolicitudDto Aplicar(this UsuarioActualizarContrato c) => new()
    {
        Id = c.Id, Nombres = c.Nombres, Apellidos = c.Apellidos, Email = c.Email,
        PermisoVisualizacionId = c.PermisoVisualizacionId, EstaActivo = c.EstaActivo
    };

    public static CrearGrupoSolicitudDto Aplicar(this GrupoCrearContrato c) => new() { NombreGrupo = c.NombreGrupo };

    public static ActualizarGrupoSolicitudDto Aplicar(this GrupoActualizarContrato c) => new()
    {
        Id = c.Id, NombreGrupo = c.NombreGrupo, EstaActivo = c.EstaActivo
    };

    public static GrupoEntidadSolicitudDto Aplicar(this GrupoEntidadContrato c) => new() { GrupoId = c.GrupoId, EntidadId = c.EntidadId };

    public static GrupoUsuarioSolicitudDto Aplicar(this GrupoUsuarioContrato c) => new() { GrupoId = c.GrupoId, EntidadUsuarioId = c.EntidadUsuarioId };

    // ---- Respuestas: caso de uso -> contrato ----

    public static PaginaGestion<TContrato> APagina<TOrigen, TContrato>(this ResultadoPaginado<TOrigen> r, Func<TOrigen, TContrato> mapa) =>
        new(r.Total, r.Pagina, r.TamanoPagina, r.Elementos.Select(mapa).ToList());

    /// <summary>Catálogo de estados: solo los que tienen identificador numérico público (<c>IdLegacy</c>).</summary>
    public static List<CatalogoContrato> ACatalogo(this IEnumerable<ObtenerTodosEstadosRespuestaDto> estados) =>
        estados.Where(e => e.IdLegacy.HasValue).OrderBy(e => e.IdLegacy)
            .Select(e => new CatalogoContrato(e.IdLegacy.Value, e.Descripcion)).ToList();

    /// <summary>Catálogo de entidades: solo las que tienen identificador numérico público (<c>IdLegacy</c>).</summary>
    public static List<CatalogoContrato> ACatalogo(this IEnumerable<ObtenerTodosEntidadesRespuestaDto> entidades) =>
        entidades.Where(e => e.IdLegacy.HasValue).OrderBy(e => e.Descripcion).ThenBy(e => e.IdLegacy)
            .Select(e => new CatalogoContrato(e.IdLegacy.Value, e.Descripcion)).ToList();

    public static SolicitudItemContrato AItem(this BuscarSolicitudesPaginadoRespuestaDto s) => new(
        s.Id.ToString(),
        new SolicitudContrato(
            s.Id.ToString(), s.Codigo ?? "", s.Identificacion ?? "", s.Celular ?? "", s.Email ?? "", s.Usuario ?? "",
            s.FechaIngreso, s.FechaVigencia, s.IngresoGestorDocumental ?? 0, s.SignUuid ?? "", s.DocId ?? "",
            s.UrlFirma ?? "", s.MotivoRechazo ?? "", s.SolicitudValida ?? 0,
            new CatalogoContrato(s.EstadoIdLegacy ?? 0, s.EstadoDescripcion ?? ""),
            new CatalogoContrato(s.EntidadIdLegacy ?? 0, s.EntidadDescripcion ?? ""),
            s.TipoId is null ? null : new CatalogoContrato(s.TipoIdLegacy ?? 0, s.TipoDescripcion ?? ""),
            s.Detalles.Select(d => new SolicitudDetalleContrato(
                d.Id.ToString(), d.Orden ?? 0, d.Email ?? "",
                new CatalogoContrato(d.EstadoIdLegacy ?? 0, d.EstadoDescripcion ?? ""))).ToList()));

    public static SolicitudBasicaContrato ABasica(this BuscarSolicitudUnicaSinDocumentoDatosDto d)
    {
        var s = d.Solicitud;
        return new SolicitudBasicaContrato(
            d.SolicitudId.ToString(),
            new SolicitudBasicaDetalleContrato(
                s.Id.ToString(),
                new CatalogoContrato(s.Estado?.Id ?? 0, s.Estado?.Descipcion ?? ""),
                new CatalogoContrato(s.Entidad?.Id ?? 0, s.Entidad?.Descipcion ?? ""),
                s.Email ?? "", s.Celular ?? "", s.FechaIngreso, s.UrlFirma ?? "",
                new Dictionary<string, string>()));
    }

    public static PermisosUsuarioContrato AContrato(this PermisosPorEmailRespuestaDto p) =>
        new(p.UsuarioId, p.Email, new PermisoContrato(p.Permiso.Id, p.Permiso.Descripcion));

    public static PermisoContrato AContrato(this PermisoVisualizacionRespuestaDto p) => new(p.Id, p.Descripcion);

    public static UsuarioEntidadContrato AContrato(this UsuarioEntidadRespuestaDto u) => new(
        u.Id, u.Nombres, u.Apellidos, u.Email, u.PermisoVisualizacionId, u.PermisoVisualizacion.AContrato(), u.EstaActivo);

    public static UsuarioDeGrupoContrato AContrato(this UsuarioDeGrupoRespuestaDto u) =>
        new(u.UsuarioId, u.Nombres, u.Apellidos, u.Email, u.ConexionActiva);

    public static UsuarioNoAsignadoContrato AContrato(this UsuarioNoAsignadoRespuestaDto u) => new(u.Id, u.Nombres, u.Apellidos, u.Email);

    public static GrupoContrato AContrato(this GrupoRespuestaDto g) => new(g.Id, g.NombreGrupo, g.EstaActivo);

    public static EntidadDeGrupoContrato AContrato(this EntidadDeGrupoRespuestaDto e) => new(e.EntidadId, e.Descripcion, e.ConexionActiva);

    public static CatalogoContrato AContrato(this EntidadNoAsignadaRespuestaDto e) => new(e.Id, e.Descripcion);
}
