using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Firmas.CatalogoCredenciales.ObtenerCatalogoCredencialPorId;

public class ObtenerCatalogoCredencialPorIdManejador(IFabricaContextoBaseDatos fabricaContexto)
{
    public async Task<ObtenerCatalogoCredencialPorIdRespuestaDto> EjecutarAsync(Guid id)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var credencial = await dbContext.CatalogoCredenciales
            .AsNoTracking()
            .Where(c => c.Id == id && !c.EsEliminado)
            .Select(c => new ObtenerCatalogoCredencialPorIdRespuestaDto
            {
                Id = c.Id,
                Url = c.Url,
                Token = c.Token,
                Token2 = c.Token2,
                Usuario = c.Usuario,
                Contrasena = c.Contrasena,
                Otp = c.Otp,
                Identificador = c.Identificador,
                Entorno = c.Entorno,
                PlantillaHtml = c.PlantillaHtml,
                Activo = c.Activo
            })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundAppException("CatalogoCredencial", id);

        return credencial;
    }
}
