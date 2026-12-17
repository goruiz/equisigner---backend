using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Estado;
using Equisigner.Features.Firmas.Notificaciones.EnviarNotificacionSolicitud;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionCrm;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionSolicitud;
using Equisigner.Features.Firmas.Solicitud.Crear;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.RechazarSolicitud;

/// <summary>
/// Equivalente al legacy <c>Solicitud.Rechazar(ViewModels.RechazarDocumento)</c> (Modelos/Solicitud.cs):
/// marca la solicitud original como valida, crea una nueva solicitud hija con estado "Rechazado"
/// (IdDependiente apuntando a la original), envia la notificacion de rechazo y ejecuta la
/// redireccion best-effort hacia la aplicacion cliente.
///
/// Si el guid es de un <c>SolicitudDetalle</c> (firmante de una solicitud masiva), el rechazo se registra
/// como un nuevo detalle de la misma solicitud maestra, igual que al firmar. El legacy lo guardaba en
/// <c>Solicitud</c> sin invalidar el detalle, por lo que el enlace rechazado seguia habilitado.
/// </summary>
public class RechazarSolicitudManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<RechazarSolicitudSolicitudDto> validador,
    EnviarNotificacionSolicitudManejador enviarNotificacionManejador,
    EnviarRedireccionSolicitudManejador enviarRedireccionManejador,
    EnviarRedireccionCrmManejador enviarRedireccionCrmManejador)
{
    private const string IdentificadorPlantillaRechazo = "PLANTILLACORREOELECTRONICORECHAZADO";

    /// <summary>Rechaza la solicitud y devuelve los datos con identificadores legacy.</summary>
    public async Task<CrearSolicitudRespuestaLegacyDto> EjecutarAsync(RechazarSolicitudSolicitudDto solicitud)
    {
        var resultado = await validador.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var fechaActual = FechaEcuador.Ahora;

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var solicitudOriginal = await dbContext.Solicitudes
            .FirstOrDefaultAsync(s => s.Id == solicitud.Guid);

        var detalleOriginal = solicitudOriginal is null
            ? await dbContext.SolicitudesDetalle
                .Include(d => d.Solicitud)
                .FirstOrDefaultAsync(d => d.Id == solicitud.Guid && d.Solicitud != null)
                ?? throw new NotFoundAppException("Solicitud", solicitud.Guid)
            : null;

        if (detalleOriginal?.SolicitudValida == 1)
            throw new ReglaNegocioException("El enlace ya no se encuentra habilitado: el documento ya fue firmado o rechazado.");

        var entidadOriginalId = solicitudOriginal?.EntidadId ?? detalleOriginal!.Solicitud!.EntidadId;

        var entidad = await dbContext.EntidadesFirma
            .Include(e => e.Aplicacion)
            .FirstOrDefaultAsync(e => e.Id == entidadOriginalId)
            ?? throw new ValidacionAppException("No se encontro la entidad de la solicitud original.");

        if (entidad.IdLegacy is not > 0 || entidad.Aplicacion?.IdLegacy is not > 0)
            throw new ValidacionAppException("La entidad o su aplicacion no tiene un identificador legacy valido.");

        if ((solicitud.Entidad.HasValue && solicitud.Entidad != entidad.IdLegacy)
            || (solicitud.EntidadId.HasValue && solicitud.EntidadId != entidad.IdLegacy)
            || (solicitud.EntidadGuid.HasValue && solicitud.EntidadGuid != entidad.Id))
            throw new ValidacionAppException("La entidad indicada no corresponde a la solicitud original.");

        Guid? subEntidadId = null;
        if (solicitud.SubEntidadId is > 0)
        {
            subEntidadId = await dbContext.EntidadesFirma.AsNoTracking()
                .Where(e => e.IdLegacy == solicitud.SubEntidadId.Value)
                .Select(e => (Guid?)e.Id)
                .FirstOrDefaultAsync()
                ?? throw new ValidacionAppException("No se encontro la subentidad indicada.");
        }

        var entidadRespuesta = CrearSolicitudEntidadLegacyDto.Crear(entidad, entidad.IdLegacy.Value, entidad.Aplicacion.IdLegacy.Value);
        var estadoRechazadoId = await dbContext.Estados
                .Where(e => e.IdLegacy == ConstantesLegacy.Estados.Rechazado)
                .Select(e => e.Id)
                .FirstOrDefaultAsync();

        if (estadoRechazadoId == Guid.Empty)
            throw new NotFoundAppException("Estado 'Rechazado' no encontrado en la correlacion de estados.");

        var nuevaSolicitud = new SolicitudEntidad
        {
            Id = Guid.NewGuid(),
            EstadoId = estadoRechazadoId,
            EntidadId = entidad.Id,
            SubEntidadId = subEntidadId,
            Codigo = solicitud.Codigo,
            IdDependiente = solicitud.Guid,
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

        // Equivalente a Notificaciones.EnviarCorreoElectronico(tipo: 3) del legacy: best-effort.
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

        // Equivalente a modeloRedireccion.Enviar(...) y modeloRedireccion.SolicitarRechazo(...) del legacy.
        await enviarRedireccionManejador.EjecutarAsync(new EnviarRedireccionSolicitudSolicitudDto
        {
            SolicitudId = nuevaSolicitud.Id,
            EntidadId = nuevaSolicitud.EntidadId,
            Identificacion = nuevaSolicitud.Identificacion,
            Codigo = nuevaSolicitud.Codigo,
            IdDependiente = nuevaSolicitud.IdDependiente,
            Resultado = "Rechazado"
        });

        // Equivalente a modeloRedireccion.SolicitarRechazo(solicitud, entidad) del legacy: despacha
        // el evento hacia los sub-sistemas CRM configurados en Aplicacion.Metodos.
        // Best-effort: nunca debe interrumpir el rechazo de la solicitud ya confirmado.
        await enviarRedireccionCrmManejador.EjecutarParaSolicitudAsync(dbContext, entidad, nuevaSolicitud, ConstantesLegacy.Estados.Rechazado);

        return new CrearSolicitudRespuestaLegacyDto
        {
            Id = nuevaSolicitud.Id,
            EstadoId = ConstantesLegacy.Estados.Rechazado,
            EntidadId = entidad.IdLegacy.Value,
            Entidad = entidadRespuesta,
            SubEntidadId = solicitud.SubEntidadId is > 0 ? solicitud.SubEntidadId.Value : 0,
            TipoId = null,
            Usuario = nuevaSolicitud.Usuario,
            IdDependiente = nuevaSolicitud.IdDependiente,
            Codigo = nuevaSolicitud.Codigo,
            Identificacion = nuevaSolicitud.Identificacion,
            Celular = nuevaSolicitud.Celular,
            Email = nuevaSolicitud.Email,
            FechaIngreso = nuevaSolicitud.FechaIngreso,
            FechaVigencia = nuevaSolicitud.FechaVigencia,
            IngresoGestorDocumental = nuevaSolicitud.IngresoGestorDocumental,
            SignUuid = nuevaSolicitud.SignUuid,
            DocId = nuevaSolicitud.DocId,
            UrlFirma = nuevaSolicitud.UrlFirma,
            MotivoRechazo = nuevaSolicitud.MotivoRechazo,
            SolicitudValida = nuevaSolicitud.SolicitudValida,
            EmailNotificantes = string.Empty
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
