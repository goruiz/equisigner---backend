using Equisigner.Core.Excepciones;
using Equisigner.Features.Firmas.Entidad.ObtenerTodosEntidades;
using Equisigner.Features.Firmas.Estado.ObtenerTodosEstados;
using Equisigner.Features.Gestion.Entidades.BuscarEntidadesNoAsignadasPorGrupo;
using Equisigner.Features.Gestion.Entidades.BuscarEntidadesPorGrupo;
using Equisigner.Features.Gestion.Grupos.ActualizarGrupo;
using Equisigner.Features.Gestion.Grupos.AgregarEntidadAGrupo;
using Equisigner.Features.Gestion.Grupos.AgregarUsuarioAGrupo;
using Equisigner.Features.Gestion.Grupos.BuscarGrupos;
using Equisigner.Features.Gestion.Grupos.CrearGrupo;
using Equisigner.Features.Gestion.Grupos.EliminarGrupo;
using Equisigner.Features.Gestion.Grupos.ObtenerGrupoPorId;
using Equisigner.Features.Gestion.Grupos.QuitarEntidadDeGrupo;
using Equisigner.Features.Gestion.Grupos.QuitarUsuarioDeGrupo;
using Equisigner.Features.Gestion.Solicitudes.BuscarSolicitudBasica;
using Equisigner.Features.Gestion.Solicitudes.ConsultarSolicitudes;
using Equisigner.Features.Gestion.Solicitudes.DescargarDocumentosSolicitud;
using Equisigner.Features.Gestion.UsuariosEntidad.ActualizarUsuarioEntidad;
using Equisigner.Features.Gestion.UsuariosEntidad.BuscarUsuariosEntidad;
using Equisigner.Features.Gestion.UsuariosEntidad.BuscarUsuariosNoAsignadosPorGrupo;
using Equisigner.Features.Gestion.UsuariosEntidad.BuscarUsuariosPorGrupo;
using Equisigner.Features.Gestion.UsuariosEntidad.CrearUsuarioEntidad;
using Equisigner.Features.Gestion.UsuariosEntidad.EliminarUsuarioEntidad;
using Equisigner.Features.Gestion.UsuariosEntidad.ObtenerPermisosPorEmail;
using Equisigner.Features.Gestion.UsuariosEntidad.ObtenerPermisosVisualizacion;
using Equisigner.Features.Gestion.UsuariosEntidad.ObtenerUsuarioEntidadPorId;
using Microsoft.AspNetCore.Mvc;

namespace Equisigner.Features.Gestion.Fachada;

/// <summary>
/// Fachada de compatibilidad <c>/Gestion/*</c> (sin <c>/api</c>): cumple el contrato del frontend (rutas, verbos, envoltura
/// <c>{ datos, codigo, mensaje }</c>, typos incluidos) y delega cada operación en un manejador de Firmas o de Gestión.
/// Los endpoints solo enlazan la petición, invocan el manejador y mapean la respuesta (ver <see cref="Mapeadores"/>).
/// Los errores de validación/negocio los traduce el middleware global a <c>{ mensaje }</c> con 400/404.
/// </summary>
public static class GestionFachada
{
    /// <summary>Prefijo de la fachada, relativo a la raíz del sitio.</summary>
    public const string Prefijo = "/Gestion";

    /// <summary>Mapea los 25 endpoints del contrato bajo <see cref="Prefijo"/>.</summary>
    public static IEndpointRouteBuilder MapGestionFachada(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup(Prefijo);

        MapSolicitudes(g.MapGroup("").WithTags("Gestion - Solicitudes"));
        MapUsuarios(g.MapGroup("/UsuarioEntidad").WithTags("Gestion - UsuarioEntidad"));
        MapGrupos(g.MapGroup("/Grupo").WithTags("Gestion - Grupo"));
        MapEntidades(g.MapGroup("/Entidad").WithTags("Gestion - Entidad"));
        return app;
    }

    private static void MapSolicitudes(RouteGroupBuilder g)
    {
        g.MapPost("/Solicitud/GetByFilters", async ([FromBody] SolicitudFiltrosContrato filtros, ConsultarSolicitudesManejador manejador, CancellationToken ct) =>
            RespuestasGestion.Ok((await manejador.EjecutarAsync((filtros ?? new()).Aplicar(), ct)).APagina(s => s.AItem())))
            .WithName("Gestion_Solicitud_GetByFilters").WithSummary("Consulta paginada de solicitudes (filtros de seguridad por grupos para no administradores).");

        g.MapGet("/Solicitud/Buscar/Unico/Guid", async (string guid, BuscarSolicitudBasicaManejador manejador, CancellationToken ct) =>
            {
                var datos = await manejador.EjecutarAsync(guid, ct);
                return datos is null
                    ? RespuestasGestion.SinDatos(404, "Solicitud no encontrada")
                    : RespuestasGestion.Ok(datos.ABasica());
            })
            .WithName("Gestion_Solicitud_BuscarUnicoGuid").WithSummary("Detalle básico de una solicitud.");

        g.MapGet("/Estado/Buscar", async (ObtenerTodosEstadosManejador manejador) =>
            RespuestasGestion.Ok((await manejador.EjecutarAsync()).ACatalogo()))
            .WithName("Gestion_Estado_Buscar").WithSummary("Catálogo de estados.");

        g.MapGet("/Documento/Descargar", async (string guid, DescargarDocumentosSolicitudManejador manejador) =>
            RespuestasGestion.Arreglo(await manejador.EjecutarAsync(guid)))
            .WithName("Gestion_Documento_Descargar").WithSummary("PDFs (base64) de una solicitud, sin envoltura.");
    }

    private static void MapUsuarios(RouteGroupBuilder g)
    {
        g.MapGet("/ObtenerPermisosByEmail", async (string email, ObtenerPermisosPorEmailManejador manejador, CancellationToken ct) =>
            {
                var permisos = await manejador.EjecutarAsync(email, ct);
                return permisos is null
                    ? RespuestasGestion.SinDatos(404, "El usuario no tiene permisos asignados.")
                    : RespuestasGestion.Ok(permisos.AContrato());
            })
            .WithName("Gestion_UsuarioEntidad_ObtenerPermisosByEmail").WithSummary("Permiso del usuario actual por correo.");

        g.MapPost("/GetByFilters", async ([FromBody] UsuarioFiltrosContrato filtros, BuscarUsuariosEntidadManejador manejador, CancellationToken ct) =>
            RespuestasGestion.Ok((await manejador.EjecutarAsync((filtros ?? new()).Aplicar(), ct)).APagina(u => u.AContrato())))
            .WithName("Gestion_UsuarioEntidad_GetByFilters").WithSummary("Listado paginado de usuarios.");

        g.MapGet("/GetById", async (int id, ObtenerUsuarioEntidadPorIdManejador manejador, CancellationToken ct) =>
            RespuestasGestion.Ok((await manejador.EjecutarAsync(id, ct)).AContrato()))
            .WithName("Gestion_UsuarioEntidad_GetById").WithSummary("Un usuario.");

        g.MapPost("/Crear", async ([FromBody] UsuarioCrearContrato cuerpo, CrearUsuarioEntidadManejador manejador, CancellationToken ct) =>
            {
                await manejador.EjecutarAsync((cuerpo ?? new()).Aplicar(), ct);
                return RespuestasGestion.Escritura("Usuario creado correctamente.");
            })
            .WithName("Gestion_UsuarioEntidad_Crear").WithSummary("Crea un usuario.");

        g.MapPut("/Actualizar", async ([FromBody] UsuarioActualizarContrato cuerpo, ActualizarUsuarioEntidadManejador manejador, CancellationToken ct) =>
            {
                await manejador.EjecutarAsync((cuerpo ?? new()).Aplicar(), ct);
                return RespuestasGestion.Escritura("Usuario actualizado correctamente.");
            })
            .WithName("Gestion_UsuarioEntidad_Actualizar").WithSummary("Actualiza parcialmente un usuario.");

        g.MapDelete("/Eliminar", async (int id, EliminarUsuarioEntidadManejador manejador, CancellationToken ct) =>
            {
                await manejador.EjecutarAsync(id, ct);
                return RespuestasGestion.Escritura("Usuario eliminado correctamente.");
            })
            .WithName("Gestion_UsuarioEntidad_Eliminar").WithSummary("Elimina (lógicamente) un usuario.");

        g.MapGet("/PermisosVisualizacion", async (ObtenerPermisosVisualizacionManejador manejador, CancellationToken ct) =>
            RespuestasGestion.Ok((await manejador.EjecutarAsync(ct)).Select(p => p.AContrato()).ToList()))
            .WithName("Gestion_UsuarioEntidad_PermisosVisualizacion").WithSummary("Catálogo de permisos de visualización.");

        g.MapGet("/BuscarPorGrupo", async (int grupoId, BuscarUsuariosPorGrupoManejador manejador, CancellationToken ct) =>
            RespuestasGestion.Ok((await manejador.EjecutarAsync(grupoId, ct)).Select(u => u.AContrato()).ToList()))
            .WithName("Gestion_UsuarioEntidad_BuscarPorGrupo").WithSummary("Usuarios asignados a un grupo.");

        g.MapGet("/BuscarNoAsignadosPorGrupo", async (int grupoId, BuscarUsuariosNoAsignadosPorGrupoManejador manejador, CancellationToken ct) =>
            RespuestasGestion.Ok((await manejador.EjecutarAsync(grupoId, ct)).Select(u => u.AContrato()).ToList()))
            .WithName("Gestion_UsuarioEntidad_BuscarNoAsignadosPorGrupo").WithSummary("Usuarios no asignados a un grupo.");
    }

    private static void MapGrupos(RouteGroupBuilder g)
    {
        g.MapPost("/GetByFilters", async ([FromBody] GrupoFiltrosContrato filtros, BuscarGruposManejador manejador, CancellationToken ct) =>
            RespuestasGestion.Ok((await manejador.EjecutarAsync((filtros ?? new()).Aplicar(), ct)).APagina(x => x.AContrato())))
            .WithName("Gestion_Grupo_GetByFilters").WithSummary("Listado paginado de grupos.");

        g.MapGet("/GetById", async (int id, ObtenerGrupoPorIdManejador manejador, CancellationToken ct) =>
            RespuestasGestion.Ok(new GrupoDetalleContrato((await manejador.EjecutarAsync(id, ct)).AContrato())))
            .WithName("Gestion_Grupo_GetById").WithSummary("Un grupo (anidado en datos.grupo).");

        g.MapPost("/Crear", async ([FromBody] GrupoCrearContrato cuerpo, CrearGrupoManejador manejador, CancellationToken ct) =>
            {
                await manejador.EjecutarAsync((cuerpo ?? new()).Aplicar(), ct);
                return RespuestasGestion.Escritura("Grupo creado correctamente.");
            })
            .WithName("Gestion_Grupo_Crear").WithSummary("Crea un grupo activo.");

        g.MapPut("/Actualizar", async ([FromBody] GrupoActualizarContrato cuerpo, ActualizarGrupoManejador manejador, CancellationToken ct) =>
            {
                await manejador.EjecutarAsync((cuerpo ?? new()).Aplicar(), ct);
                return RespuestasGestion.Escritura("Grupo actualizado correctamente.");
            })
            .WithName("Gestion_Grupo_Actualizar").WithSummary("Actualiza un grupo.");

        g.MapDelete("/Eliminar", async (int id, EliminarGrupoManejador manejador, CancellationToken ct) =>
            {
                await manejador.EjecutarAsync(id, ct);
                return RespuestasGestion.Escritura("Grupo eliminado correctamente.");
            })
            .WithName("Gestion_Grupo_Eliminar").WithSummary("Elimina (lógicamente) un grupo.");

        g.MapPost("/AgregarEntidad", async ([FromBody] GrupoEntidadContrato cuerpo, AgregarEntidadAGrupoManejador manejador, CancellationToken ct) =>
            {
                await manejador.EjecutarAsync((cuerpo ?? new()).Aplicar(), ct);
                return RespuestasGestion.Escritura("Entidad asignada al grupo correctamente.");
            })
            .WithName("Gestion_Grupo_AgregarEntidad").WithSummary("Asigna o reactiva una entidad en un grupo.");

        g.MapDelete("/QuitarEntidad", async ([FromBody] GrupoEntidadContrato cuerpo, QuitarEntidadDeGrupoManejador manejador, CancellationToken ct) =>
            {
                await manejador.EjecutarAsync((cuerpo ?? new()).Aplicar(), ct);
                return RespuestasGestion.Escritura("Entidad desactivada del grupo correctamente.");
            })
            .WithName("Gestion_Grupo_QuitarEntidad").WithSummary("Desactiva una entidad de un grupo (cuerpo JSON en DELETE).");

        g.MapPost("/AgregarUsuario", async ([FromBody] GrupoUsuarioContrato cuerpo, AgregarUsuarioAGrupoManejador manejador, CancellationToken ct) =>
            {
                await manejador.EjecutarAsync((cuerpo ?? new()).Aplicar(), ct);
                return RespuestasGestion.Escritura("Usuario asignado al grupo correctamente.");
            })
            .WithName("Gestion_Grupo_AgregarUsuario").WithSummary("Asigna o reactiva un usuario en un grupo.");

        g.MapDelete("/QuitarUsuario", async ([FromBody] GrupoUsuarioContrato cuerpo, QuitarUsuarioDeGrupoManejador manejador, CancellationToken ct) =>
            {
                await manejador.EjecutarAsync((cuerpo ?? new()).Aplicar(), ct);
                return RespuestasGestion.Escritura("Usuario desactivado del grupo correctamente.");
            })
            .WithName("Gestion_Grupo_QuitarUsuario").WithSummary("Desactiva un usuario de un grupo (cuerpo JSON en DELETE).");
    }

    private static void MapEntidades(RouteGroupBuilder g)
    {
        g.MapGet("/Buscar", async (ObtenerTodosEntidadesManejador manejador) =>
            RespuestasGestion.Ok((await manejador.EjecutarAsync()).ACatalogo()))
            .WithName("Gestion_Entidad_Buscar").WithSummary("Catálogo de entidades.");

        g.MapGet("/BuscarPorGrupo", async (int grupoId, BuscarEntidadesPorGrupoManejador manejador, CancellationToken ct) =>
            RespuestasGestion.Ok((await manejador.EjecutarAsync(grupoId, ct)).Select(e => e.AContrato()).ToList()))
            .WithName("Gestion_Entidad_BuscarPorGrupo").WithSummary("Entidades asignadas a un grupo.");

        g.MapGet("/BuscarNoAsignadasPorGrupo", async (int grupoId, BuscarEntidadesNoAsignadasPorGrupoManejador manejador, CancellationToken ct) =>
            RespuestasGestion.Ok((await manejador.EjecutarAsync(grupoId, ct)).Select(e => e.AContrato()).ToList()))
            .WithName("Gestion_Entidad_BuscarNoAsignadasPorGrupo").WithSummary("Entidades no asignadas a un grupo.");
    }
}
