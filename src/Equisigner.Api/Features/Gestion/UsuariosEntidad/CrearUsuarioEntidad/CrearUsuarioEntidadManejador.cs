using Equisigner.Core.Excepciones;
using Equisigner.Core.Seguridad;
using Equisigner.Core.Utilitarios;
using Equisigner.Features.Gestion.Dominio;
using Equisigner.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Equisigner.Features.Gestion.UsuariosEntidad.CrearUsuarioEntidad;

/// <summary>Crea un usuario del portal. Reglas: campos obligatorios, correo válido y único, permiso existente.</summary>
public class CrearUsuarioEntidadManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<CrearUsuarioEntidadSolicitudDto> validador,
    IUsuarioActual usuarioActual)
{
    public async Task<UsuarioEntidadRespuestaDto> EjecutarAsync(CrearUsuarioEntidadSolicitudDto solicitud, CancellationToken cancellationToken = default)
    {
        var resultado = await validador.ValidateAsync(solicitud, cancellationToken);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        await using var db = await fabricaContexto.CrearDbContextEquisignerAsync();

        var permiso = await ReglasUsuarioEntidad.ObtenerPermisoAsync(db, solicitud.PermisoVisualizacionId, cancellationToken);
        if (await ReglasUsuarioEntidad.ExisteEmailAsync(db, solicitud.Email, null, cancellationToken))
            throw ReglasUsuarioEntidad.EmailDuplicado(solicitud.Email);

        var usuario = new UsuarioEntidad
        {
            Nombres = solicitud.Nombres.Trim(),
            Apellidos = solicitud.Apellidos.Trim(),
            Email = solicitud.Email.Trim(),
            PermisoVisualizacionId = permiso.Id,
            EstaActivo = solicitud.EstaActivo,
            FechaCreacion = FechaEcuador.Ahora,
            CreadoPor = usuarioActual.ObtenerId()
        };

        db.UsuariosEntidad.Add(usuario);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Carrera entre dos altas con el mismo correo: lo detecta el índice único.
            if (await ReglasUsuarioEntidad.ExisteEmailAsync(db, solicitud.Email, usuario.Id, cancellationToken))
                throw ReglasUsuarioEntidad.EmailDuplicado(solicitud.Email);
            throw;
        }

        return UsuarioEntidadRespuestaDto.Desde(usuario, permiso);
    }
}
