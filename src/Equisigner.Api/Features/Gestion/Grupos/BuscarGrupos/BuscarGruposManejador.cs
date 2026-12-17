using Equisigner.Core.Utilitarios;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.Grupos.BuscarGrupos;

/// <summary>Filtros opcionales del listado paginado de grupos.</summary>
public class BuscarGruposSolicitudDto
{
    public int Pagina { get; set; } = 1;
    public int TamanoPagina { get; set; } = 10;
    public string NombreGrupo { get; set; }
    public bool? EstaActivo { get; set; }
}

/// <summary>Listado paginado (en base de datos) de grupos no eliminados, ordenado por id. El nombre se busca por "contiene" sin distinguir mayúsculas.</summary>
public class BuscarGruposManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<ResultadoPaginado<GrupoRespuestaDto>> EjecutarAsync(BuscarGruposSolicitudDto filtros, CancellationToken cancellationToken = default)
    {
        var (pagina, tamano) = ResultadoPaginado<int>.Normalizar(filtros.Pagina, filtros.TamanoPagina);

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
        var consulta = db.Grupos.AsNoTracking().Where(g => !g.EsEliminado);

        if (!string.IsNullOrWhiteSpace(filtros.NombreGrupo))
        {
            var texto = filtros.NombreGrupo.Trim().ToLower();
            consulta = consulta.Where(g => g.NombreGrupo.ToLower().Contains(texto));
        }

        if (filtros.EstaActivo.HasValue)
            consulta = consulta.Where(g => g.EstaActivo == filtros.EstaActivo.Value);

        var total = await consulta.CountAsync(cancellationToken);
        var elementos = await consulta.OrderBy(g => g.Id).ApplyPaging(pagina, tamano)
            .Select(g => new GrupoRespuestaDto { Id = g.Id, NombreGrupo = g.NombreGrupo, EstaActivo = g.EstaActivo })
            .ToListAsync(cancellationToken);

        return new ResultadoPaginado<GrupoRespuestaDto>(total, pagina, tamano, elementos);
    }
}
