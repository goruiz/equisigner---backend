using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.SolicitudDetalle.Reenviar;

/// <summary>
/// Equivalente al legacy <c>SolicitudDetalle.ReEnviar(guid, emailPrincipal, emailNotificacion)</c>
/// (Modelos/SolicitudDetalle.cs): busca el detalle de solicitud por guid con estado "Guardado" y
/// SolicitudValida == 0, y reenvia el correo de notificacion al email principal y de notificacion.
/// </summary>
public class ReenviarSolicitudDetalleManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    EnviarNotificacionSolicitudManejador enviarNotificacionManejador)
{
    public async Task<ReenviarSolicitudDetalleRespuestaDto> EjecutarAsync(Guid guid, string emailPrincipal, string emailNotificacion, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var estadoGuardadoId = await dbContext.Estados
            .Where(e => e.IdLegacy == ConstantesLegacy.Estados.Guardado)
            .Select(e => e.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (estadoGuardadoId == Guid.Empty)
            throw new NotFoundAppException("Estado 'Guardado' no encontrado en la correlacion de estados.");

        var detalle = await dbContext.SolicitudesDetalle
            .Include(d => d.Solicitud)
            .ThenInclude(s => s!.Entidad)
            .FirstOrDefaultAsync(d =>
                d.Id == guid &&
                d.EstadoId == estadoGuardadoId &&
                d.SolicitudValida == 0,
                cancellationToken)
            ?? throw new NotFoundAppException("SolicitudDetalle", guid);

        if (detalle.Solicitud is null || detalle.Solicitud.Entidad is null)
            throw new ReglaNegocioException("No se pudo determinar la Solicitud o Entidad asociada al detalle.");

        await enviarNotificacionManejador.EjecutarAsync(new EnviarNotificacionSolicitudSolicitudDto
        {
            SolicitudId = detalle.Solicitud.Id,
            EntidadId = detalle.Solicitud.EntidadId,
            Identificacion = detalle.Identificacion ?? string.Empty,
            Email = emailPrincipal,
            EmailNotificantes = emailNotificacion,
            Codigo = detalle.Solicitud.Codigo,
            UrlFirma = detalle.UrlFirma ?? string.Empty
        }, cancellationToken);

        return new ReenviarSolicitudDetalleRespuestaDto
        {
            Enviado = true,
            Mensaje = "Éxito"
        };
    }
}
