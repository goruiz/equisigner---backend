using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionCrm;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionSolicitud;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.RechazarSolicitud;

/// <summary>
/// Marca la solicitud original como valida, crea una nueva solicitud hija con estado "Rechazado"
/// (IdDependiente apuntando a la original), envia la notificacion de rechazo y ejecuta la
/// redireccion best-effort hacia la aplicacion cliente.
///
/// Si el guid es de un <c>SolicitudDetalle</c> (firmante de una solicitud masiva), el rechazo se registra
/// como un nuevo detalle de la misma solicitud maestra, igual que al firmar, e invalida el detalle
/// original para que el enlace rechazado deje de estar habilitado.
/// </summary>
public class RechazarSolicitudManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<RechazarSolicitudSolicitudDto> validador,
    EnviarNotificacionSolicitudManejador enviarNotificacionManejador,
    EnviarRedireccionSolicitudManejador enviarRedireccionManejador,
    EnviarRedireccionCrmManejador enviarRedireccionCrmManejador)
{
    private const string IdentificadorPlantillaRechazo = "PLANTILLACORREOELECTRONICORECHAZADO";

    /// <summary>Rechaza la solicitud y devuelve la solicitud de rechazo creada.</summary>
    public async Task<RechazarSolicitudRespuestaDto> EjecutarAsync(RechazarSolicitudSolicitudDto solicitud)
    {
        var resultado = await validador.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var fechaActual = FechaEcuador.Ahora;

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var solicitudOriginal = await dbContext.Solicitudes
            .FirstOrDefaultAsync(s => s.Id == solicitud.SolicitudId);

        var detalleOriginal = solicitudOriginal is null
            ? await dbContext.SolicitudesDetalle
                .Include(d => d.Solicitud)
                .FirstOrDefaultAsync(d => d.Id == solicitud.SolicitudId && d.Solicitud != null)
                ?? throw new NotFoundAppException("Solicitud", solicitud.SolicitudId)
            : null;

        if (detalleOriginal?.SolicitudValida == 1)
            throw new ReglaNegocioException("El enlace ya no se encuentra habilitado: el documento ya fue firmado o rechazado.");

        var entidadOriginalId = solicitudOriginal?.EntidadId ?? detalleOriginal!.Solicitud!.EntidadId;

        var entidad = await dbContext.EntidadesFirma
            .FirstOrDefaultAsync(e => e.Id == entidadOriginalId)
            ?? throw new ValidacionAppException("No se encontro la entidad de la solicitud original.");

        if (solicitud.EntidadId != entidad.Id)
            throw new ValidacionAppException("La entidad indicada no corresponde a la solicitud original.");

        if (solicitud.SubEntidadId.HasValue
            && !await dbContext.EntidadesFirma.AsNoTracking().AnyAsync(e => e.Id == solicitud.SubEntidadId.Value))
            throw new ValidacionAppException("No se encontro la subentidad indicada.");

        var estadoRechazadoId = await dbContext.ObtenerEstadoIdAsync(CodigosCatalogo.Estados.Rechazado);

        var nuevaSolicitud = new SolicitudEntidad
        {
            Id = Guid.NewGuid(),
            EstadoId = estadoRechazadoId,
            EntidadId = entidad.Id,
            SubEntidadId = solicitud.SubEntidadId,
            Codigo = solicitud.Codigo,
            IdDependiente = solicitud.SolicitudId,
            Identificacion = solicitud.Identificacion,
            Email = solicitud.Email,
            Celular = solicitud.Celular,
            FechaIngreso = fechaActual,
            FechaVigencia = fechaActual.AddMonths(entidad.MesesVigencia),
            IngresoGestorDocumental = 0,
            SignUuid = string.Empty,
            DocId = string.Empty,
            UrlFirma = string.Empty,
            MotivoRechazo = solicitud.MotivoRechazo,
            SolicitudValida = 0,
            Usuario = solicitud.Usuario
        };

        // En el masivo nuevaSolicitud no se persiste: solo transporta los datos a la notificacion, los callbacks y la respuesta.
        if (detalleOriginal is not null)
        {
            detalleOriginal.SolicitudValida = 1;
            dbContext.SolicitudesDetalle.Add(CrearDetalleRechazado(detalleOriginal, nuevaSolicitud));
        }
        else
        {
            solicitudOriginal!.SolicitudValida = 1;
            dbContext.Solicitudes.Add(nuevaSolicitud);
        }

        await using (var transaccion = await dbContext.Database.BeginTransactionAsync())
        {
            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();
        }

        // Notificacion de rechazo (best-effort).
        await enviarNotificacionManejador.EjecutarAsync(new EnviarNotificacionSolicitudSolicitudDto
        {
            SolicitudId = nuevaSolicitud.Id,
            EntidadId = nuevaSolicitud.EntidadId,
            Identificacion = nuevaSolicitud.Identificacion,
            Email = nuevaSolicitud.Email,
            Codigo = nuevaSolicitud.Codigo,
            UrlFirma = nuevaSolicitud.UrlFirma ?? string.Empty,
            IdentificadorPlantilla = IdentificadorPlantillaRechazo
        });

        // Callback HTTP hacia la aplicacion cliente (best-effort).
        await enviarRedireccionManejador.EjecutarAsync(new EnviarRedireccionSolicitudSolicitudDto
        {
            SolicitudId = nuevaSolicitud.Id,
            EntidadId = nuevaSolicitud.EntidadId,
            Identificacion = nuevaSolicitud.Identificacion,
            Codigo = nuevaSolicitud.Codigo,
            IdDependiente = nuevaSolicitud.IdDependiente,
            Resultado = "Rechazado"
        });

        // Despacha el evento hacia los sistemas CRM configurados en Aplicacion.Metodos.
        // Best-effort: nunca debe interrumpir el rechazo de la solicitud ya confirmado.
        await enviarRedireccionCrmManejador.EjecutarParaSolicitudAsync(dbContext, entidad, nuevaSolicitud, CodigosCatalogo.Estados.Rechazado);

        return new RechazarSolicitudRespuestaDto
        {
            Id = nuevaSolicitud.Id,
            SolicitudOriginalId = solicitud.SolicitudId,
            EstadoId = nuevaSolicitud.EstadoId,
            EntidadId = nuevaSolicitud.EntidadId,
            SubEntidadId = nuevaSolicitud.SubEntidadId,
            Identificacion = nuevaSolicitud.Identificacion,
            MotivoRechazo = solicitud.MotivoRechazo,
            FechaIngreso = nuevaSolicitud.FechaIngreso,
            FechaVigencia = nuevaSolicitud.FechaVigencia
        };
    }

    /// <summary>Detalle hijo con estado Rechazado, ligado a la misma solicitud maestra y en el mismo orden que el original.</summary>
    private static SolicitudDetalleEntidad CrearDetalleRechazado(SolicitudDetalleEntidad original, SolicitudEntidad rechazo) => new()
    {
        Id = rechazo.Id,
        SolicitudId = original.SolicitudId,
        EstadoId = rechazo.EstadoId,
        IdDependiente = original.Id,
        Identificacion = rechazo.Identificacion,
        Email = rechazo.Email,
        EmailNotificantes = original.EmailNotificantes,
        Celular = rechazo.Celular,
        FechaIngreso = rechazo.FechaIngreso,
        FechaVigencia = rechazo.FechaVigencia,
        IngresoGestorDocumental = 0,
        SignUuid = string.Empty,
        DocId = string.Empty,
        UrlFirma = string.Empty,
        MotivoRechazo = rechazo.MotivoRechazo,
        SolicitudValida = 0,
        Usuario = rechazo.Usuario,
        Orden = original.Orden
    };
}
