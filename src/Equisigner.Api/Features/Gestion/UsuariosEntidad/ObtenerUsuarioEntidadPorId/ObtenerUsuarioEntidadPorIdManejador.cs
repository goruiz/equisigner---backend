using Equisigner.Core.Excepciones;
using Equisigner.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.UsuariosEntidad.ObtenerUsuarioEntidadPorId;

/// <summary>Obtiene un usuario no eliminado por id; lanza <see cref="NotFoundAppException"/> si no existe.</summary>
public class ObtenerUsuarioEntidadPorIdManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<UsuarioEntidadRespuestaDto> EjecutarAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        var usuario = await db.UsuariosEntidad.AsNoTracking()
            .Include(u => u.PermisoVisualizacion)
            .FirstOrDefaultAsync(u => u.Id == id && !u.EsEliminado, cancellationToken)
            ?? throw new NotFoundAppException($"No existe el usuario con id {id}.");

        return UsuarioEntidadRespuestaDto.Desde(usuario, usuario.PermisoVisualizacion);
    }
}
