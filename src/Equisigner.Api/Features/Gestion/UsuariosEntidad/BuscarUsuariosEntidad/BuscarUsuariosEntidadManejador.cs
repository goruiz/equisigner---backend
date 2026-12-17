using Equisigner.Core.Utilitarios;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.UsuariosEntidad.BuscarUsuariosEntidad;

/// <summary>Listado paginado (en base de datos) de usuarios no eliminados, ordenado por id.</summary>
public class BuscarUsuariosEntidadManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<ResultadoPaginado<UsuarioEntidadRespuestaDto>> EjecutarAsync(BuscarUsuariosEntidadSolicitudDto filtros, CancellationToken cancellationToken = default)
    {
        var (pagina, tamano) = ResultadoPaginado<int>.Normalizar(filtros.Pagina, filtros.TamanoPagina);

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        var consulta = db.UsuariosEntidad.AsNoTracking().Where(u => !u.EsEliminado);

        if (!string.IsNullOrWhiteSpace(filtros.Nombres))
        {
            var texto = filtros.Nombres.Trim().ToLower();
            consulta = consulta.Where(u => u.Nombres.ToLower().Contains(texto));
        }

        if (!string.IsNullOrWhiteSpace(filtros.Apellidos))
        {
            var texto = filtros.Apellidos.Trim().ToLower();
            consulta = consulta.Where(u => u.Apellidos.ToLower().Contains(texto));
        }

        if (!string.IsNullOrWhiteSpace(filtros.Email))
        {
            var texto = filtros.Email.Trim().ToLower();
            consulta = consulta.Where(u => u.Email.ToLower().Contains(texto));
        }

        if (filtros.EstaActivo.HasValue)
            consulta = consulta.Where(u => u.EstaActivo == filtros.EstaActivo.Value);

        var total = await consulta.CountAsync(cancellationToken);
        var elementos = await consulta
            .OrderBy(u => u.Id)
            .ApplyPaging(pagina, tamano)
            .Select(u => new UsuarioEntidadRespuestaDto
            {
                Id = u.Id,
                Nombres = u.Nombres,
                Apellidos = u.Apellidos,
                Email = u.Email,
                PermisoVisualizacionId = u.PermisoVisualizacionId,
                PermisoVisualizacion = new PermisoVisualizacionRespuestaDto
                {
                    Id = u.PermisoVisualizacion.Id,
                    Descripcion = u.PermisoVisualizacion.Descripcion
                },
                EstaActivo = u.EstaActivo
            })
            .ToListAsync(cancellationToken);

        return new ResultadoPaginado<UsuarioEntidadRespuestaDto>(total, pagina, tamano, elementos);
    }
}
