using Equisigner.Core.Seguridad;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.UsuarioPortal.UsuarioMenu.AsignarMenuUsuarioPortal;

/// <summary>
/// Equivalente al legacy <c>Usuario.AgregarMenu</c> (Modelos/Usuario.cs): asigna una opcion de
/// menu a un usuario del portal. A diferencia del legacy, valida existencia de usuario/menu y
/// evita duplicados activos.
/// </summary>
public class AsignarMenuUsuarioPortalManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<AsignarMenuUsuarioPortalSolicitudDto> validador,
    IUsuarioActual usuarioActual)
{
    public async Task<AsignarMenuUsuarioPortalRespuestaDto> EjecutarAsync(AsignarMenuUsuarioPortalSolicitudDto solicitud)
    {
        var resultado = await validador.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var usuarioId = usuarioActual.ObtenerId();

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        await using var transaccion = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var existeUsuario = await dbContext.UsuariosPortal
                .AnyAsync(u => u.Id == solicitud.UsuarioPortalId && !u.EsEliminado);
            if (!existeUsuario)
                throw new ReglaNegocioException("No se encontro el usuario del portal indicado.");

            var existeMenu = await dbContext.Menus
                .AnyAsync(m => m.Id == solicitud.MenuId && !m.EsEliminado);
            if (!existeMenu)
                throw new ReglaNegocioException("No se encontro el menu indicado.");

            var yaAsignado = await dbContext.UsuariosPortalMenu
                .AnyAsync(x => x.UsuarioPortalId == solicitud.UsuarioPortalId && x.MenuId == solicitud.MenuId && x.Activo && !x.EsEliminado);
            if (yaAsignado)
                throw new ReglaNegocioException("El menu ya se encuentra asignado a este usuario del portal.");

            var nuevaAsignacion = new UsuarioPortalMenuEntidad
            {
                Id = Guid.NewGuid(),
                UsuarioPortalId = solicitud.UsuarioPortalId,
                MenuId = solicitud.MenuId,
                Activo = true,
                FechaCreacion = FechaEcuador.Ahora,
                CreadoPor = usuarioId
            };

            await dbContext.UsuariosPortalMenu.AddAsync(nuevaAsignacion);
            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            return new AsignarMenuUsuarioPortalRespuestaDto
            {
                Id = nuevaAsignacion.Id,
                UsuarioPortalId = nuevaAsignacion.UsuarioPortalId,
                MenuId = nuevaAsignacion.MenuId
            };
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            throw;
        }
    }
}
