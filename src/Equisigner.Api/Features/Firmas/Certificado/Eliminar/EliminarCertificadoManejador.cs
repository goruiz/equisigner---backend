using Equisigner.Core.Seguridad;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Certificado.Eliminar;

public class EliminarCertificadoManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IUsuarioActual usuarioActual)
{
    public async Task<EliminarCertificadoRespuestaDto> EjecutarAsync(Guid id)
    {
        var usuarioId = usuarioActual.ObtenerId();

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        await using var transaccion = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var certificado = await dbContext.Certificados.FindAsync(id);
            if (certificado is null || certificado.EsEliminado)
                throw new NotFoundAppException("Certificado", id);

            certificado.EsEliminado = true;
            certificado.FechaEliminacion = FechaEcuador.Ahora;
            certificado.EliminadoPor = usuarioId;
            certificado.Activo = false;

            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            return new EliminarCertificadoRespuestaDto(true);
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            throw;
        }
    }
}
