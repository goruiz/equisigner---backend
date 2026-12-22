using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Equisigner.Features.Firmas.CatalogoCredenciales;
using Equisigner.Features.Firmas.Solicitud.PreFirmar.Infraestructura;
using Equisigner.Infrastructure.Persistence;
using Equisigner.Core.Excepciones;
using Equisigner.Core.Utilitarios;

namespace Equisigner.Features.Firmas.Solicitud.Reproceso.EjecutarReprocesos;

/// <summary>
/// Reenvia a Azure
/// Service Bus (credencial "CONEXIONCOLASAZUREREPROCESOFIRMA") todos los reprocesos pendientes
/// con estado "Reprocesar" y actualiza cada uno a "ReprocesadoEnviado" tras el envio exitoso.
/// Procesa cada registro de forma independiente: un fallo individual no detiene el lote.
///
/// El historial de estados se registra con logging estructurado (<see cref="ILogger{TCategoryName}"/>).
/// </summary>
public class EjecutarReprocesosManejador(
    IFabricaContextoBaseDatos fabricaContexto,
    ICatalogoCredencialesQueryService catalogoCredencialesQueryService,
    IColaPreFirmaClient colaPreFirmaClient,
    ILogger<EjecutarReprocesosManejador> logger)
{
    private const string IdentificadorColaAzure = "CONEXIONCOLASAZUREREPROCESOFIRMA";

    public async Task<EjecutarReprocesosRespuestaDto> EjecutarAsync()
    {
        var credencialAzure = await catalogoCredencialesQueryService.BuscarPorIdentificadorAsync(IdentificadorColaAzure)
            ?? throw new ReglaNegocioException("No se encontro la URL de las colas de Azure.");

        await using var dbContext = await fabricaContexto.CrearDbContextEquisignerAsync();

        var estadoReprocesarId = await dbContext.ObtenerEstadoIdAsync(CodigosCatalogo.Estados.Reprocesar);
        var estadoReprocesadoEnviadoId = await dbContext.ObtenerEstadoIdAsync(CodigosCatalogo.Estados.ReprocesadoEnviado);

        var reprocesosPendientes = await dbContext.Reprocesos
            .Where(r => r.EstadoId == estadoReprocesarId)
            .ToListAsync();

        var totalEnviados = 0;
        var totalFallidos = 0;

        foreach (var reproceso in reprocesosPendientes)
        {
            try
            {
                var mensajeJson = JsonSerializer.Serialize(reproceso);

                await colaPreFirmaClient.EnviarMensajeAsync(
                    credencialAzure.Token ?? string.Empty,
                    credencialAzure.Usuario ?? string.Empty,
                    mensajeJson);

                reproceso.EstadoId = estadoReprocesadoEnviadoId;
                reproceso.Fecha = FechaEcuador.Ahora;
                await dbContext.SaveChangesAsync();

                logger.LogInformation(
                    "Reproceso {ReprocesoId} reenviado a la cola de Azure y actualizado a estado ReprocesadoEnviado {EstadoId}",
                    reproceso.Id, reproceso.EstadoId);

                totalEnviados++;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "No se pudo reenviar el reproceso {ReprocesoId} a la cola de Azure", reproceso.Id);
                totalFallidos++;
            }
        }

        return new EjecutarReprocesosRespuestaDto
        {
            TotalProcesados = reprocesosPendientes.Count,
            TotalEnviados = totalEnviados,
            TotalFallidos = totalFallidos
        };
    }
}
