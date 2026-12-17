using Equisigner.Core.Excepciones;
using Equisigner.Core.Seguridad;
using Equisigner.Core.Utilitarios;
using Equisigner.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.UsuariosEntidad.ActualizarUsuarioEntidad;

/// <summary>Actualiza parcialmente un usuario: solo se modifican los campos presentes en la solicitud. El correo sigue siendo único.</summary>
public class ActualizarUsuarioEntidadManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<ActualizarUsuarioEntidadSolicitudDto> validador,
    IUsuarioActual usuarioActual)
{
    public async Task<UsuarioEntidadRespuestaDto> EjecutarAsync(ActualizarUsuarioEntidadSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultado = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        var usuario = await db.UsuariosEntidad.FirstOrDefaultAsync(u => u.Id == solicitud.Id && !u.EsEliminado, cancellationToken)
            ?? throw new NotFoundAppException($"No existe el usuario con id {solicitud.Id}.");

        if (solicitud.Nombres is not null) usuario.Nombres = solicitud.Nombres.Trim();
        if (solicitud.Apellidos is not null) usuario.Apellidos = solicitud.Apellidos.Trim();

        if (solicitud.Email is not null)
        {
            if (await ReglasUsuarioEntidad.ExisteEmailAsync(db, solicitud.Email, usuario.Id, cancellationToken))
                throw ReglasUsuarioEntidad.EmailDuplicado(solicitud.Email);
            usuario.Email = solicitud.Email.Trim();
        }

        if (solicitud.PermisoVisualizacionId.HasValue)
        {
            var nuevo = await ReglasUsuarioEntidad.ObtenerPermisoAsync(db, solicitud.PermisoVisualizacionId.Value, cancellationToken);
            usuario.PermisoVisualizacionId = nuevo.Id;
        }

        if (solicitud.EstaActivo.HasValue) usuario.EstaActivo = solicitud.EstaActivo.Value;

        usuario.FechaModificacion = FechaEcuador.Ahora;
        usuario.ModificadoPor = usuarioActual.ObtenerId();

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (solicitud.Email is not null && await ReglasUsuarioEntidad.ExisteEmailAsync(db, solicitud.Email, usuario.Id, cancellationToken))
                throw ReglasUsuarioEntidad.EmailDuplicado(solicitud.Email);
            throw;
        }

        var permiso = await db.PermisosVisualizacion.AsNoTracking().FirstAsync(p => p.Id == usuario.PermisoVisualizacionId, cancellationToken);
        return UsuarioEntidadRespuestaDto.Desde(usuario, permiso);
    }
}
