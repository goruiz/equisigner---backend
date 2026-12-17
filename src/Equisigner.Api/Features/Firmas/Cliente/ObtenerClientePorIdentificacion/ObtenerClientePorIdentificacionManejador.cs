using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Firmas.Cliente.ObtenerClientePorIdentificacion;

/// <summary>Retorna un cliente del catalogo Equisigner por su identificacion.</summary>
public class ObtenerClientePorIdentificacionManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<ObtenerClientePorIdentificacionRespuestaDto> EjecutarAsync(string identificacion)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var cliente = await dbContext.Clientes
            .AsNoTracking()
            .Where(c => !c.EsEliminado && c.Identificacion == identificacion)
            .Select(c => new ObtenerClientePorIdentificacionRespuestaDto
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
            .FirstOrDefaultAsync()
            ?? throw new NotFoundAppException($"Cliente con identificacion '{identificacion}' no encontrado.");

        return cliente;
    }
}
