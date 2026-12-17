using Equisigner.Core.Seguridad;
using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.UsuarioPortal.Usuario.CambiarEstadoUsuarioPortal;

/// <summary>
/// Equivalente al legacy <c>Usuario.Eliminar</c> (Modelos/Usuario.cs): en el legacy no elimina
/// fisicamente, alterna el campo Estado. Aqui se replica ese comportamiento sobre el campo
/// Activo, manteniendo paridad funcional con el flujo del front (activar/desactivar acceso).
/// </summary>
public class CambiarEstadoUsuarioPortalManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IUsuarioActual usuarioActual)
{
    public async Task<CambiarEstadoUsuarioPortalRespuestaDto> EjecutarAsync(Guid usuarioPortalId)
    {
        var usuarioId = usuarioActual.ObtenerId();

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        await using var transaccion = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var usuarioPortal = await dbContext.UsuariosPortal
                .Where(u => u.Id == usuarioPortalId && !u.EsEliminado)
                .FirstOrDefaultAsync()
                ?? throw new ReglaNegocioException("No se encontro el usuario del portal indicado.");

            usuarioPortal.Activo = !usuarioPortal.Activo;
            usuarioPortal.FechaModificacion = FechaEcuador.Ahora;
            usuarioPortal.ModificadoPor = usuarioId;

            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            return new CambiarEstadoUsuarioPortalRespuestaDto
            {
                Id = usuarioPortal.Id,
                Activo = usuarioPortal.Activo
            };
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            throw;
        }
    }
}
