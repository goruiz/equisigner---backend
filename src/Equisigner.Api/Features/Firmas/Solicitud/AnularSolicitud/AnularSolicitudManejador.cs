using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionSolicitud;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.AnularSolicitud;

/// <summary>
/// Anula una solicitud creando una nueva solicitud "hija" con estado Cancelado.
/// <c>EjecutarAsync</c> anula la ultima solicitud vigente por Identificacion + Entidad y
/// <c>EjecutarPorGuidAsync</c> anula una solicitud por su Id exacto.
/// No envia notificacion, solo ejecuta la redireccion (Resultado = "Cancelado").
/// </summary>
public class AnularSolicitudManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<AnularSolicitudSolicitudDto> validador,
    IValidator<AnularSolicitudGuidSolicitudDto> validadorGuid,
    EnviarRedireccionSolicitudManejador enviarRedireccionManejador)
{
    public async Task<AnularSolicitudRespuestaDto> EjecutarAsync(AnularSolicitudSolicitudDto solicitud)
    {
        var resultado = await validador.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        if (!await dbContext.EntidadesFirma.AnyAsync(e => e.Id == solicitud.EntidadId))
            throw new NotFoundAppException("No se encontro la entidad de firma especificada.");

        if (solicitud.SubEntidadId.HasValue
            && !await dbContext.EntidadesFirma.AnyAsync(e => e.Id == solicitud.SubEntidadId.Value))
            throw new NotFoundAppException("No se encontro la sub-entidad de firma especificada.");

        var consulta = dbContext.Solicitudes
            .Where(s => s.Identificacion == solicitud.Identificacion && s.EntidadId == solicitud.EntidadId);

        if (solicitud.SubEntidadId.HasValue)
            consulta = consulta.Where(s => s.SubEntidadId == solicitud.SubEntidadId);

        var solicitudOriginal = await consulta
            .OrderByDescending(s => s.FechaVigencia)
            .FirstOrDefaultAsync()
            ?? throw new NotFoundAppException("Solicitud", $"{solicitud.Identificacion}/{solicitud.EntidadId}");

        return await CrearSolicitudCanceladaAsync(dbContext, solicitudOriginal);
    }

    public async Task<AnularSolicitudRespuestaDto> EjecutarPorGuidAsync(AnularSolicitudGuidSolicitudDto solicitud)
    {
        var resultado = await validadorGuid.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var solicitudOriginal = await dbContext.Solicitudes.FirstOrDefaultAsync(s => s.Id == solicitud.SolicitudId)
            ?? throw new NotFoundAppException("Solicitud", solicitud.SolicitudId);

        // Solo al anular por Id se marca la solicitud original como valida.
        solicitudOriginal.SolicitudValida = 1;

        return await CrearSolicitudCanceladaAsync(dbContext, solicitudOriginal);
    }

    private async Task<AnularSolicitudRespuestaDto> CrearSolicitudCanceladaAsync(
        BddEquisignerContext dbContext,
        SolicitudEntidad solicitudOriginal)
    {
        var mesesVigencia = await dbContext.EntidadesFirma
            .Where(e => e.Id == solicitudOriginal.EntidadId)
            .Select(e => (int?)e.MesesVigencia)
            .FirstOrDefaultAsync()
            ?? throw new NotFoundAppException($"No se encontro la entidad '{solicitudOriginal.EntidadId}'.");

        var estadoCanceladoId = await dbContext.ObtenerEstadoIdAsync(CodigosCatalogo.Estados.Cancelado);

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
                FechaVigencia = fechaActual.AddMonths(mesesVigencia),
                IngresoGestorDocumental = 0,
                SignUuid = string.Empty,
                DocId = string.Empty,
                UrlFirma = string.Empty,
                MotivoRechazo = string.Empty,
                SolicitudValida = 1,
                Usuario = solicitudOriginal.Usuario
            };

            dbContext.Solicitudes.Add(nuevaSolicitud);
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
                SolicitudOriginalId = solicitudOriginal.Id,
                EstadoId = nuevaSolicitud.EstadoId,
                EntidadId = nuevaSolicitud.EntidadId,
                SubEntidadId = nuevaSolicitud.SubEntidadId,
                Codigo = nuevaSolicitud.Codigo,
                Identificacion = nuevaSolicitud.Identificacion,
                FechaIngreso = nuevaSolicitud.FechaIngreso,
                FechaVigencia = nuevaSolicitud.FechaVigencia
            };
        }
        catch (Exception)
        {
            await transaccion.RollbackAsync();
            throw;
        }
    }
}
