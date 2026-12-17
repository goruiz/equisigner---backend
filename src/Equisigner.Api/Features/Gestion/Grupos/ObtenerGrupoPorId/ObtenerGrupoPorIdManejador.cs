using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Gestion.Grupos.ObtenerGrupoPorId;

/// <summary>Obtiene un grupo no eliminado por id; lanza <c>NotFoundAppException</c> si no existe.</summary>
public class ObtenerGrupoPorIdManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<GrupoRespuestaDto> EjecutarAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();
        return GrupoRespuestaDto.Desde(await ReglasGrupo.ObtenerGrupoAsync(db, id, cancellationToken));
    }
}
