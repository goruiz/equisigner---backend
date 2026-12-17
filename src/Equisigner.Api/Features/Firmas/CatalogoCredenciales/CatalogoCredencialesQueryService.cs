using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.CatalogoCredenciales;

/// <inheritdoc cref="ICatalogoCredencialesQueryService"/>
public class CatalogoCredencialesQueryService(IFabricaContextoBaseDatos fabricaContexto) : ICatalogoCredencialesQueryService
{
    public async Task<CatalogoCredencialEntidad?> BuscarPorIdentificadorAsync(string identificador, CancellationToken cancellationToken = default)
    {
        var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        return await dbContext.CatalogoCredenciales
            .Where(c => c.Identificador == identificador && c.Activo && !c.EsEliminado)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
