using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;
using Equisigner.Features.Firmas.Solicitud.FirmarSolicitud.Infraestructura;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.Reenviar;

/// <summary>Reenvia el enlace original de una solicitud individual pendiente y vigente.</summary>
public class ReenviarSolicitudManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IEnvioNotificacionSolicitud enviarNotificacionManejador)
{
    /// <summary>Comprueba el estado y reenvia la solicitud al correo registrado.</summary>
    public async Task<ReenviarSolicitudRespuestaDto> EjecutarAsync(Guid guid, CancellationToken cancellationToken = default)
    {
        if (guid == Guid.Empty)
            throw new ReglaNegocioException("El identificador de la solicitud es obligatorio.");

        await using var control = await ControlIntentoFirma.AdquirirAsync(fabricaContexto, "Solicitud", guid, cancellationToken);
        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        var solicitud = await dbContext.Solicitudes.AsNoTracking()
            .Include(s => s.Estado)
            .Include(s => s.Tipo)
            .FirstOrDefaultAsync(s => s.Id == guid, cancellationToken)
            ?? throw new NotFoundAppException("Solicitud", guid);

        if (solicitud.Tipo?.IdLegacy == ConstantesLegacy.Tipo.Maestra)
            throw new ReglaNegocioException("El reenvio individual no admite solicitudes maestras.");
        if (solicitud.Estado?.IdLegacy is not (ConstantesLegacy.Estados.Guardado or ConstantesLegacy.Estados.Enviado) || solicitud.SolicitudValida != 0)
            throw new ReglaNegocioException("La solicitud no esta pendiente de firma o se encuentra en proceso.");
        if (FechaEcuador.Ahora > solicitud.FechaVigencia)
            throw new ReglaNegocioException("La solicitud ha caducado; no se puede reenviar su enlace.");
        if (string.IsNullOrWhiteSpace(solicitud.Email) || string.IsNullOrWhiteSpace(solicitud.UrlFirma))
            throw new ReglaNegocioException("La solicitud no tiene un correo o enlace de firma registrado.");

        var tieneResultado = await dbContext.Solicitudes.AsNoTracking().AnyAsync(s =>
            s.Id != guid && s.IdDependiente == guid && s.Estado != null &&
            (s.Estado.IdLegacy == ConstantesLegacy.Estados.Firmado ||
             s.Estado.IdLegacy == ConstantesLegacy.Estados.Rechazado ||
             s.Estado.IdLegacy == ConstantesLegacy.Estados.Cancelado ||
             s.Estado.IdLegacy == ConstantesLegacy.Estados.Fallido), cancellationToken);
        if (tieneResultado)
            throw new ReglaNegocioException("La solicitud ya tiene un resultado registrado y no se puede reenviar.");

        if (await dbContext.IntentosFirma.AsNoTracking().AnyAsync(i => i.Tipo == "Solicitud" && i.GuidOrigen == guid, cancellationToken))
            throw new ReglaNegocioException("La solicitud tiene un intento de firma y requiere revision antes de reenviarse.");

        await enviarNotificacionManejador.EnviarConConfirmacionAsync(new EnviarNotificacionSolicitudSolicitudDto
        {
            SolicitudId = solicitud.Id,
            EntidadId = solicitud.EntidadId,
            Identificacion = solicitud.Identificacion,
            Email = solicitud.Email,
            Codigo = solicitud.Codigo,
            UrlFirma = solicitud.UrlFirma
        }, cancellationToken);

        return new ReenviarSolicitudRespuestaDto
        {
            SolicitudId = solicitud.Id,
            Enviado = true,
            FechaVigencia = solicitud.FechaVigencia
        };
    }
}
