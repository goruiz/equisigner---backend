using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.Reproceso.RegistrarReproceso;

/// <summary>
/// Registra un reproceso con estado "Reprocesar" para una solicitud que fallo al firmar. Se
/// invoca de forma best-effort desde <c>FallarSolicitudManejador</c>, sin interrumpir el flujo
/// de registro de la firma fallida si el guardado del reproceso fallara.
///
/// El historial de cambios de estado se registra con logging estructurado (<see cref="ILogger{TCategoryName}"/>).
/// </summary>
public class RegistrarReprocesoManejador(IFabricaContextoBaseDatos fabricaContexto, ILogger<RegistrarReprocesoManejador> logger)
{
    public async Task<RegistrarReprocesoRespuestaDto> EjecutarAsync(RegistrarReprocesoSolicitudDto solicitud)
    {
        var fechaActual = FechaEcuador.Ahora;

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var estadoReprocesarId = await dbContext.ObtenerEstadoIdAsync(CodigosCatalogo.Estados.Reprocesar);

        var reproceso = new ReprocesoEntidad
        {
            Id = Guid.NewGuid(),
            SolicitudIdDependiente = solicitud.SolicitudIdDependiente,
            EstadoId = estadoReprocesarId,
            EntidadId = solicitud.EntidadId,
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
