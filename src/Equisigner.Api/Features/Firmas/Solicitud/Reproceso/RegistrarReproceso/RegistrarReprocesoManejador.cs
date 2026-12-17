using Microsoft.EntityFrameworkCore;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.Reproceso.RegistrarReproceso;

/// <summary>
/// Equivalente al legacy <c>Reprocesos.Guardar(ErrorFirma datos)</c> (Modelos/Reprocesos.cs):
/// registra un reproceso con estado "Reprocesar" para una solicitud que fallo al firmar. Se
/// invoca de forma best-effort desde <c>FallarSolicitudManejador</c>, sin interrumpir el flujo
/// de registro de la firma fallida si el guardado del reproceso fallara.
///
/// El legacy conservaba un historial de cada cambio de estado en la tabla "ReprocesoDetalle"
/// (Modelos/ReprocesoDetalle.cs, invocada desde <c>modeloReprocesoDetalle.Guardar</c>). Esa tabla
/// solo crecia como log (sin logica de negocio ni consumidores) y en PRD nunca se depuraba. En
/// esta migracion se reemplaza por logging estructurado (<see cref="ILogger{TCategoryName}"/>),
/// que ofrece la misma trazabilidad de cambios de estado sin persistir una tabla de auditoria
/// que no aporta valor funcional.
/// </summary>
public class RegistrarReprocesoManejador(IFabricaContextoBaseDatos fabricaContexto, ILogger<RegistrarReprocesoManejador> logger)
{
    public async Task<RegistrarReprocesoRespuestaDto> EjecutarAsync(RegistrarReprocesoSolicitudDto solicitud)
    {
        var fechaActual = FechaEcuador.Ahora;

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var entidadId = await dbContext.EntidadesFirma
            .Where(e => e.IdLegacy == solicitud.EntidadId)
            .Select(e => e.Id)
            .FirstOrDefaultAsync();

        var estadoReprocesarId = await dbContext.Estados
            .Where(e => e.IdLegacy == ConstantesLegacy.Estados.Reprocesar)
            .Select(e => e.Id)
            .FirstOrDefaultAsync();

        var reproceso = new ReprocesoEntidad
        {
            Id = Guid.NewGuid(),
            SolicitudIdDependiente = solicitud.SolicitudIdDependiente,
            EstadoId = estadoReprocesarId != Guid.Empty ? estadoReprocesarId : solicitud.EstadoId,
            EntidadId = entidadId,
            Identificacion = solicitud.Identificacion,
            Email = solicitud.Email,
            Mensaje = solicitud.Mensaje,
            Trama = solicitud.Trama,
            Fecha = fechaActual
        };

        await dbContext.Reprocesos.AddAsync(reproceso);
        await dbContext.SaveChangesAsync();

        logger.LogInformation(
            "Reproceso {ReprocesoId} registrado para solicitud dependiente {SolicitudIdDependiente} con estado {EstadoId}",
            reproceso.Id, reproceso.SolicitudIdDependiente, reproceso.EstadoId);

        return new RegistrarReprocesoRespuestaDto
        {
            Id = reproceso.Id,
            SolicitudIdDependiente = reproceso.SolicitudIdDependiente,
            EstadoId = reproceso.EstadoId,
            Fecha = reproceso.Fecha
        };
    }
}
