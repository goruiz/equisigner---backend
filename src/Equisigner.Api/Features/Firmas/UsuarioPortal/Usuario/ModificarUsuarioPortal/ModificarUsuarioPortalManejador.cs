using Equisigner.Core.Seguridad;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.UsuarioPortal.Usuario.ModificarUsuarioPortal;

/// <summary>
/// Equivalente al legacy <c>Usuario.Modificar</c> (Modelos/Usuario.cs): actualiza Nombre y Rol
/// de un usuario del portal existente.
/// </summary>
public class ModificarUsuarioPortalManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<ModificarUsuarioPortalSolicitudDto> validador,
    IUsuarioActual usuarioActual)
{
    public async Task<ModificarUsuarioPortalRespuestaDto> EjecutarAsync(ModificarUsuarioPortalSolicitudDto solicitud)
    {
        var resultado = await validador.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var usuarioId = usuarioActual.ObtenerId();

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        await using var transaccion = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var usuarioPortal = await dbContext.UsuariosPortal
                .Where(u => u.Id == solicitud.UsuarioPortalId && !u.EsEliminado)
                .FirstOrDefaultAsync()
                ?? throw new ReglaNegocioException("No se encontro el usuario del portal indicado.");

            usuarioPortal.Nombre = solicitud.Nombre;
            usuarioPortal.Rol = solicitud.Rol;
            usuarioPortal.FechaModificacion = FechaEcuador.Ahora;
            usuarioPortal.ModificadoPor = usuarioId;

            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            return new ModificarUsuarioPortalRespuestaDto
            {
                Id = usuarioPortal.Id,
                Nombre = usuarioPortal.Nombre,
                Email = usuarioPortal.Email,
                Rol = usuarioPortal.Rol,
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
