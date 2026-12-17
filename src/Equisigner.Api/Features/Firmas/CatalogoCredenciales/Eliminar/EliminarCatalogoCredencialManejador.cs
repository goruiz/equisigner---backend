using Equisigner.Core.Seguridad;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.CatalogoCredenciales.Eliminar;

public class EliminarCatalogoCredencialManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IUsuarioActual usuarioActual)
{
    public async Task<EliminarCatalogoCredencialRespuestaDto> EjecutarAsync(Guid id)
    {
        var usuarioId = usuarioActual.ObtenerId();

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        await using var transaccion = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var credencial = await dbContext.CatalogoCredenciales.FindAsync(id);
            if (credencial is null || credencial.EsEliminado)
                throw new NotFoundAppException("CatalogoCredencial", id);

            credencial.EsEliminado = true;
            credencial.FechaEliminacion = FechaEcuador.Ahora;
            credencial.EliminadoPor = usuarioId;
            credencial.Activo = false;

            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            return new EliminarCatalogoCredencialRespuestaDto(true);
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            throw;
        }
    }
}
