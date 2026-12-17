using Equisigner.Core.Seguridad;
using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.UsuarioPortal.UsuarioMenu.DesasignarMenuUsuarioPortal;

/// <summary>
/// Equivalente al legacy <c>Usuario.EliminarMenu</c> (Modelos/Usuario.cs): en el legacy borra
/// fisicamente la relacion UsuarioMenu. Aqui se aplica borrado logico (ISoftDelete), siguiendo
/// la convencion estandar de auditoria del proyecto.
/// </summary>
public class DesasignarMenuUsuarioPortalManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IUsuarioActual usuarioActual)
{
    public async Task<DesasignarMenuUsuarioPortalRespuestaDto> EjecutarAsync(Guid usuarioPortalMenuId)
    {
        var usuarioId = usuarioActual.ObtenerId();

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        await using var transaccion = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var asignacion = await dbContext.UsuariosPortalMenu
                .Where(x => x.Id == usuarioPortalMenuId && !x.EsEliminado)
                .FirstOrDefaultAsync()
                ?? throw new ReglaNegocioException("No se encontro la asignacion de menu indicada.");

            asignacion.EsEliminado = true;
            asignacion.FechaEliminacion = FechaEcuador.Ahora;
            asignacion.EliminadoPor = usuarioId;
            asignacion.Activo = false;

            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            return new DesasignarMenuUsuarioPortalRespuestaDto
            {
                Id = asignacion.Id,
                Eliminado = true
            };
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            throw;
        }
    }
}
