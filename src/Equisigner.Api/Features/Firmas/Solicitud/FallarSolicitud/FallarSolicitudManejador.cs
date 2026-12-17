using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionCrm;
using Equisigner.Features.Firmas.Redireccion.EnviarRedireccionSolicitud;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.FallarSolicitud;

/// <summary>
/// Equivalente al legacy <c>Solicitud.Fallida(ViewModels.ErrorFirma)</c> (Modelos/Solicitud.cs):
/// marca la solicitud original como valida, crea una nueva solicitud hija con estado "Fallido"
/// (IdDependiente apuntando a la original) y ejecuta la redireccion best-effort hacia la
/// aplicacion cliente y hacia los sub-sistemas CRM configurados.
/// </summary>
public class FallarSolicitudManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    IValidator<FallarSolicitudSolicitudDto> validador,
    EnviarRedireccionSolicitudManejador enviarRedireccionManejador,
    EnviarRedireccionCrmManejador enviarRedireccionCrmManejador)
{
    public async Task<FallarSolicitudRespuestaDto> EjecutarAsync(FallarSolicitudSolicitudDto solicitud)
    {
        var resultado = await validador.ValidateAsync(solicitud);
        if (!resultado.IsValid)
            throw new ValidacionAppException(resultado.Errors);

        var fechaActual = FechaEcuador.Ahora;

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();
        await using var transaccion = await dbContext.Database.BeginTransactionAsync();

        try
        {
            var solicitudOriginal = await dbContext.Solicitudes
                .FirstOrDefaultAsync(s => s.Id == solicitud.Guid);

            if (solicitudOriginal is null)
                throw new NotFoundAppException("Solicitud", solicitud.Guid);

            var entidad = await dbContext.EntidadesFirma
                .FirstOrDefaultAsync(e => e.IdLegacy == solicitud.EntidadId);

            if (entidad is null)
                throw new ValidacionAppException($"No se encontro la Entidad con Id '{solicitud.EntidadId}'.");

            var estadoFallidoId = await dbContext.Estados
                .Where(e => e.IdLegacy == ConstantesLegacy.Estados.Fallido)
                .Select(e => e.Id)
                .FirstOrDefaultAsync();

            if (estadoFallidoId == Guid.Empty)
                throw new NotFoundAppException("Estado 'Fallido' no encontrado en la correlacion de estados.");

            solicitudOriginal.SolicitudValida = 1;

            var nuevaSolicitud = new SolicitudEntidad
            {
                Id = Guid.NewGuid(),
                EstadoId = estadoFallidoId,
                EntidadId = entidad.Id,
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
                MotivoRechazo = solicitud.Error ?? string.Empty,
                SolicitudValida = 0,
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
                Resultado = "Fallido"
            });

            await enviarRedireccionCrmManejador.EjecutarParaSolicitudAsync(dbContext, entidad, nuevaSolicitud, ConstantesLegacy.Estados.Fallido);

            return new FallarSolicitudRespuestaDto
            {
                Id = nuevaSolicitud.Id,
                IdDependiente = nuevaSolicitud.IdDependiente,
                Identificacion = nuevaSolicitud.Identificacion,
                MotivoRechazo = nuevaSolicitud.MotivoRechazo ?? string.Empty,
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
