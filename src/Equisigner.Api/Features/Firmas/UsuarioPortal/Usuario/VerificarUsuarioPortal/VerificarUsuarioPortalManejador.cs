using Equisigner.Core.Seguridad;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.UsuarioPortal.Usuario.VerificarUsuarioPortal;

/// <summary>
/// Equivalente al legacy <c>Usuario.Verificar</c> (Modelos/Usuario.cs): busca el usuario del
/// portal por email; si no existe lo crea y le asigna el menu por defecto "SolicitudDetalle".
/// Retorna los menus asignados ordenados por <c>Orden</c>.
/// </summary>
public class VerificarUsuarioPortalManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<VerificarUsuarioPortalSolicitudDto> validador,
    IUsuarioActual usuarioActual)
{
    private const string MenuPorDefectoAcronimo = "SolicitudDetalle";

    public async Task<VerificarUsuarioPortalRespuestaDto> EjecutarAsync(VerificarUsuarioPortalSolicitudDto solicitud)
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
                .FirstOrDefaultAsync(u => !u.EsEliminado && u.Email == solicitud.Email);

            if (usuarioPortal is null)
            {
                usuarioPortal = new UsuarioPortalEntidad
                {
                    Id = Guid.NewGuid(),
                    Nombre = solicitud.Nombre,
                    Email = solicitud.Email,
                    Rol = solicitud.Rol,
                    Activo = true,
                    FechaCreacion = FechaEcuador.Ahora,
                    CreadoPor = usuarioId
                };

                await dbContext.UsuariosPortal.AddAsync(usuarioPortal);

                var menuPorDefecto = await dbContext.Menus
                    .FirstOrDefaultAsync(m => !m.EsEliminado && m.Acronimo == MenuPorDefectoAcronimo);

                if (menuPorDefecto is not null)
                {
                    await dbContext.UsuariosPortalMenu.AddAsync(new UsuarioPortalMenuEntidad
                    {
                        Id = Guid.NewGuid(),
                        UsuarioPortalId = usuarioPortal.Id,
                        MenuId = menuPorDefecto.Id,
                        Activo = true,
                        FechaCreacion = FechaEcuador.Ahora,
                        CreadoPor = usuarioId
                    });
                }

                await dbContext.SaveChangesAsync();
            }

            var menusAsignados = await dbContext.UsuariosPortalMenu
                .Where(um => !um.EsEliminado && um.Activo && um.UsuarioPortalId == usuarioPortal.Id)
                .Join(dbContext.Menus.Where(m => !m.EsEliminado),
                    um => um.MenuId,
                    m => m.Id,
                    (um, m) => m)
                .OrderBy(m => m.Orden)
                .Select(m => new VerificarUsuarioPortalMenuDto
                {
                    MenuId = m.Id,
                    Acronimo = m.Acronimo,
                    Descripcion = m.Descripcion,
                    Icono = m.Icono,
                    Ruta = m.Ruta,
                    Orden = m.Orden
                })
                .ToListAsync();

            await transaccion.CommitAsync();

            return new VerificarUsuarioPortalRespuestaDto
            {
                UsuarioPortalId = usuarioPortal.Id,
                Email = usuarioPortal.Email ?? solicitud.Email,
                Menus = menusAsignados
            };
        }
        catch
        {
            await transaccion.RollbackAsync();
            throw;
        }
    }
}
