using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;

namespace Equisigner.Features.Firmas.Cliente.ObtenerTodosClientes;

/// <summary>Retorna el catalogo completo de clientes (Equisigner), excluyendo eliminados logicamente.</summary>
public class ObtenerTodosClientesManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<IEnumerable<ObtenerTodosClientesRespuestaDto>> EjecutarAsync()
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        return await dbContext.Clientes
            .AsNoTracking()
            .Where(c => !c.EsEliminado)
            .Select(c => new ObtenerTodosClientesRespuestaDto
            {
                Id = c.Id,
                Identificacion = c.Identificacion,
                Nombres = c.Nombres,
                ApellidoPaterno = c.ApellidoPaterno,
                ApellidoMaterno = c.ApellidoMaterno,
                Provincia = c.Provincia,
                Ciudad = c.Ciudad,
                Direccion = c.Direccion
            })
            .ToListAsync();
    }
}
