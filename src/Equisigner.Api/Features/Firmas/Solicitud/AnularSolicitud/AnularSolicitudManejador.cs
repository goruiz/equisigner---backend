using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionSolicitud;
using Equisigner.Features.Firmas.Solicitud.ObtenerSolicitudPorGuid;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.AnularSolicitud;

/// <summary>
/// Equivalente al legacy <c>Solicitud.Anular(identificacion, entidadId)</c> y
/// <c>Solicitud.AnularGuid(guid)</c> (Modelos/Solicitud.cs): comparten la logica de creacion
/// de la solicitud hija con estado "Cancelado". <c>EjecutarAsync</c> busca la ultima solicitud
/// vigente por Identificacion+EntidadId y <c>EjecutarPorGuidAsync</c> busca por Id exacto.
/// No envia notificacion, solo ejecuta la redireccion (Resultado = "Cancelado").
/// </summary>
public class AnularSolicitudManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<AnularSolicitudSolicitudDto> validador,
    IValidator<AnularSolicitudGuidSolicitudDto> validadorGuid,
    EnviarRedireccionSolicitudManejador enviarRedireccionManejador)
{
    public async Task<RespuestaEnvelopeDto<AnularSolicitudRespuestaDto>> EjecutarAsync(AnularSolicitudSolicitudDto solicitud)
    {
        try
        {
            return Exito(await AnularAsync(solicitud));
        }
        catch (Exception e)
        {
            return Error(e);
        }
    }

    public async Task<RespuestaEnvelopeDto<AnularSolicitudRespuestaDto>> EjecutarPorGuidAsync(AnularSolicitudGuidSolicitudDto solicitud)
    {
        try
        {
            return Exito(await AnularPorGuidAsync(solicitud));
        }
        catch (NotFoundAppException)
        {
            return new RespuestaEnvelopeDto<AnularSolicitudRespuestaDto>
            {
                Codigo = 500,
                Mensaje = "No se encontraron datos con el código de solicitud",
                Datos = null
            };
        }
        catch (Exception e)
        {
            return Error(e);
        }
    }

    private static RespuestaEnvelopeDto<AnularSolicitudRespuestaDto> Exito(AnularSolicitudRespuestaDto datos) => new()
    {
        Codigo = 200,
        Mensaje = "Éxito",
        Datos = datos
    };

    private static RespuestaEnvelopeDto<AnularSolicitudRespuestaDto> Error(Exception e) => new()
    {
        Codigo = 500,
        Mensaje = "Error al anular solicitud: " + e.Message,
        Datos = null
    };

    private async Task<AnularSolicitudRespuestaDto> AnularAsync(AnularSolicitudSolicitudDto solicitud)
    {
        var resultado = await validador.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var entidadId = await dbContext.EntidadesFirma
            .Where(e => e.IdLegacy == solicitud.EntidadId)
            .Select(e => e.Id)
            .FirstOrDefaultAsync();

        if (entidadId == Guid.Empty)
            throw new ReglaNegocioException("No se encontro la entidad de firma especificada.");

        Guid? subEntidadId = null;
        if (solicitud.SubEntidadId.HasValue && solicitud.SubEntidadId.Value > 0)
        {
            subEntidadId = await dbContext.EntidadesFirma
                .Where(e => e.IdLegacy == solicitud.SubEntidadId.Value)
                .Select(e => (Guid?)e.Id)
                .FirstOrDefaultAsync()
                ?? throw new ReglaNegocioException("No se encontro la sub-entidad de firma especificada.");
        }

        var consulta = dbContext.Solicitudes
            .Where(s => s.Identificacion == solicitud.Identificacion && s.EntidadId == entidadId);

        if (subEntidadId.HasValue)
            consulta = consulta.Where(s => s.SubEntidadId == subEntidadId);

        var solicitudOriginal = await consulta
            .OrderByDescending(s => s.FechaVigencia)
            .FirstOrDefaultAsync();

        if (solicitudOriginal is null)
            throw new NotFoundAppException("Solicitud", $"{solicitud.Identificacion}/{solicitud.EntidadId}");

        return await CrearSolicitudCanceladaAsync(dbContext, solicitudOriginal);
    }

    private async Task<AnularSolicitudRespuestaDto> AnularPorGuidAsync(AnularSolicitudGuidSolicitudDto solicitud)
    {
        var resultado = await validadorGuid.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var solicitudOriginal = await dbContext.Solicitudes
            .FirstOrDefaultAsync(s => s.Id == solicitud.Guid);

        if (solicitudOriginal is null)
            throw new NotFoundAppException("Solicitud", solicitud.Guid);

        // Equivalente a ActualizarSolicitudValida(guid) del legacy (solo en AnularGuid).
        solicitudOriginal.SolicitudValida = 1;

        return await CrearSolicitudCanceladaAsync(dbContext, solicitudOriginal);
    }

    private async Task<AnularSolicitudRespuestaDto> CrearSolicitudCanceladaAsync(
        BddEquisignerContext dbContext,
        SolicitudEntidad solicitudOriginal)
    {
        var entidad = await dbContext.EntidadesFirma
            .FirstOrDefaultAsync(e => e.Id == solicitudOriginal.EntidadId);

        if (entidad is null)
            throw new ValidacionAppException($"No se encontro la Entidad con Id '{solicitudOriginal.EntidadId}'.");

        var estadoCanceladoId = await dbContext.Estados
            .Where(e => e.IdLegacy == ConstantesLegacy.Estados.Cancelado)
            .Select(e => e.Id)
            .FirstOrDefaultAsync();

        if (estadoCanceladoId == Guid.Empty)
            throw new NotFoundAppException("Estado 'Cancelado' no encontrado en la correlacion de estados.");

        await using var transaccion = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var fechaActual = FechaEcuador.Ahora;

            var nuevaSolicitud = new SolicitudEntidad
            {
                Id = Guid.NewGuid(),
                EstadoId = estadoCanceladoId,
                EntidadId = solicitudOriginal.EntidadId,
                SubEntidadId = solicitudOriginal.SubEntidadId,
                Codigo = solicitudOriginal.Codigo,
                IdDependiente = solicitudOriginal.Id,
                Identificacion = solicitudOriginal.Identificacion,
                Email = string.Empty,
                Celular = string.Empty,
                FechaIngreso = fechaActual,
                FechaVigencia = fechaActual.AddMonths(entidad.MesesVigencia),
                IngresoGestorDocumental = 0,
                SignUuid = string.Empty,
                DocId = string.Empty,
                UrlFirma = string.Empty,
                MotivoRechazo = string.Empty,
                SolicitudValida = 1,
                Usuario = solicitudOriginal.Usuario
            };

            await dbContext.Solicitudes.AddAsync(nuevaSolicitud);
            await dbContext.SaveChangesAsync();
            await transaccion.CommitAsync();

            await enviarRedireccionManejador.EjecutarAsync(new EnviarRedireccionSolicitudSolicitudDto
            {
                SolicitudId = nuevaSolicitud.Id,
                EntidadId = nuevaSolicitud.EntidadId,
                Identificacion = nuevaSolicitud.Identificacion,
                Codigo = nuevaSolicitud.Codigo,
                IdDependiente = nuevaSolicitud.IdDependiente,
                Resultado = "Cancelado"
            });

            return new AnularSolicitudRespuestaDto
            {
                Id = nuevaSolicitud.Id,
                EstadoId = ConstantesLegacy.Estados.Cancelado,
                EntidadId = entidad.IdLegacy ?? 0,
                Codigo = nuevaSolicitud.Codigo,
                IdDependiente = nuevaSolicitud.IdDependiente,
                Identificacion = nuevaSolicitud.Identificacion,
                Email = nuevaSolicitud.Email,
                EmailNotificantes = string.Empty,
                Celular = nuevaSolicitud.Celular,
                FechaIngreso = nuevaSolicitud.FechaIngreso,
                FechaVigencia = nuevaSolicitud.FechaVigencia,
                IngresoGestorDocumental = nuevaSolicitud.IngresoGestorDocumental,
                SignUuid = nuevaSolicitud.SignUuid,
                DocId = nuevaSolicitud.DocId,
                UrlFirma = nuevaSolicitud.UrlFirma,
                MotivoRechazo = nuevaSolicitud.MotivoRechazo,
                SolicitudValida = nuevaSolicitud.SolicitudValida
            };
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            throw;
        }
    }
}
