using Microsoft.EntityFrameworkCore;
using Equisigner.Core.Utilitarios;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Solicitud.BuscarSolicitudes;

/// <summary>
/// Equivalente al legacy <c>Solicitud.GetByFilters</c> / "Buscar/Completo" (Modelos/Solicitud.cs):
/// busca solicitudes de firma aplicando filtros opcionales por Estado, Entidad, Tipo,
/// Identificacion, Usuario y rango de FechaIngreso. <see cref="EjecutarPaginadoAsync"/> añade paginación en base de datos,
/// búsqueda por texto del id y restricción por entidades permitidas, sin alterar el contrato de <see cref="EjecutarAsync"/>.
/// </summary>
public class BuscarSolicitudesManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<List<BuscarSolicitudesRespuestaDto>> EjecutarAsync(BuscarSolicitudesSolicitudDto filtros, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var consulta = AplicarFiltros(dbContext.Solicitudes.AsNoTracking(), filtros);

        return await consulta
            .OrderByDescending(s => s.FechaIngreso)
            .Select(s => new BuscarSolicitudesRespuestaDto
            {
                Id = s.Id,
                EstadoId = s.EstadoId,
                EstadoDescripcion = s.Estado != null ? s.Estado.Descripcion : null,
                EntidadId = s.EntidadId,
                EntidadDescripcion = s.Entidad != null ? s.Entidad.Descripcion : null,
                TipoId = s.TipoId,
                Usuario = s.Usuario,
                Codigo = s.Codigo,
                Identificacion = s.Identificacion,
                Email = s.Email,
                FechaIngreso = s.FechaIngreso,
                FechaVigencia = s.FechaVigencia
            })
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Búsqueda paginada (Skip/Take y conteo en base de datos). Ordena por <c>FechaIngreso</c> descendente (y por <c>Id</c> para
    /// un orden estable entre páginas). Incluye estado, entidad, tipo y firmantes de cada solicitud de la página.
    /// </summary>
    public async Task<ResultadoPaginado<BuscarSolicitudesPaginadoRespuestaDto>> EjecutarPaginadoAsync(
        BuscarSolicitudesSolicitudDto filtros, int pagina, int tamanoPagina, CancellationToken cancellationToken = default)
    {
        var (paginaNormalizada, tamano) = ResultadoPaginado<int>.Normalizar(pagina, tamanoPagina);

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var consulta = AplicarFiltros(dbContext.Solicitudes.AsNoTracking(), filtros);
        var total = await consulta.CountAsync(cancellationToken);

        var elementos = await consulta
            .OrderByDescending(s => s.FechaIngreso)
            .ThenBy(s => s.Id)
            .ApplyPaging(paginaNormalizada, tamano)
            .Select(s => new BuscarSolicitudesPaginadoRespuestaDto
            {
                Id = s.Id,
                Codigo = s.Codigo,
                Identificacion = s.Identificacion,
                Celular = s.Celular,
                Email = s.Email,
                Usuario = s.Usuario,
                FechaIngreso = s.FechaIngreso,
                FechaVigencia = s.FechaVigencia,
                IngresoGestorDocumental = s.IngresoGestorDocumental,
                SignUuid = s.SignUuid,
                DocId = s.DocId,
                UrlFirma = s.UrlFirma,
                MotivoRechazo = s.MotivoRechazo,
                SolicitudValida = s.SolicitudValida,
                EstadoId = s.EstadoId,
                EstadoIdLegacy = s.Estado != null ? s.Estado.IdLegacy : null,
                EstadoDescripcion = s.Estado != null ? s.Estado.Descripcion : null,
                EntidadId = s.EntidadId,
                EntidadIdLegacy = s.Entidad != null ? s.Entidad.IdLegacy : null,
                EntidadDescripcion = s.Entidad != null ? s.Entidad.Descripcion : null,
                TipoId = s.TipoId,
                TipoIdLegacy = s.Tipo != null ? s.Tipo.IdLegacy : null,
                TipoDescripcion = s.Tipo != null ? s.Tipo.Descripcion : null
            })
            .ToListAsync(cancellationToken);

        if (elementos.Count > 0)
        {
            var ids = elementos.Select(e => e.Id).ToList();
            var detalles = await dbContext.SolicitudesDetalle
                .AsNoTracking()
                .Where(d => d.SolicitudId != null && ids.Contains(d.SolicitudId.Value))
                .OrderBy(d => d.Orden)
                .Select(d => new
                {
                    SolicitudId = d.SolicitudId.Value,
                    Detalle = new BuscarSolicitudesPaginadoDetalleDto
                    {
                        Id = d.Id,
                        Orden = d.Orden,
                        Email = d.Email,
                        EstadoId = d.EstadoId,
                        EstadoIdLegacy = d.Estado != null ? d.Estado.IdLegacy : null,
                        EstadoDescripcion = d.Estado != null ? d.Estado.Descripcion : null
                    }
                })
                .ToListAsync(cancellationToken);

            var porSolicitud = detalles.ToLookup(d => d.SolicitudId, d => d.Detalle);
            foreach (var elemento in elementos)
                elemento.Detalles = porSolicitud[elemento.Id].ToList();
        }

        return new ResultadoPaginado<BuscarSolicitudesPaginadoRespuestaDto>(total, paginaNormalizada, tamano, elementos);
    }

    private static IQueryable<SolicitudEntidad> AplicarFiltros(IQueryable<SolicitudEntidad> consulta, BuscarSolicitudesSolicitudDto filtros)
    {
        if (filtros.EstadoId.HasValue)
            consulta = consulta.Where(s => s.EstadoId == filtros.EstadoId.Value);

        if (filtros.EntidadId.HasValue)
            consulta = consulta.Where(s => s.EntidadId == filtros.EntidadId.Value);

        if (filtros.TipoId.HasValue)
            consulta = consulta.Where(s => s.TipoId == filtros.TipoId.Value);

        if (!string.IsNullOrWhiteSpace(filtros.Identificacion))
            consulta = consulta.Where(s => s.Identificacion == filtros.Identificacion);

        if (!string.IsNullOrWhiteSpace(filtros.Usuario))
            consulta = consulta.Where(s => s.Usuario == filtros.Usuario);

        if (filtros.FechaIngresoDesde.HasValue)
            consulta = consulta.Where(s => s.FechaIngreso >= filtros.FechaIngresoDesde.Value);

        if (filtros.FechaIngresoHasta.HasValue)
            consulta = consulta.Where(s => s.FechaIngreso <= filtros.FechaIngresoHasta.Value);

        if (!string.IsNullOrWhiteSpace(filtros.SolicitudIdTexto))
        {
            var texto = filtros.SolicitudIdTexto.Trim().ToLower();
            consulta = consulta.Where(s => s.Id.ToString().ToLower().Contains(texto));
        }

        if (filtros.EntidadIdsPermitidas is not null)
        {
            var permitidas = filtros.EntidadIdsPermitidas.ToList();
            consulta = consulta.Where(s => permitidas.Contains(s.EntidadId));
        }

        return consulta;
    }
}
