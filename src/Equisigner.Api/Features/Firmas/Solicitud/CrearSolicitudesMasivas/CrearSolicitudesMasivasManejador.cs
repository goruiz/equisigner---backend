using System.Collections.Concurrent;
using Equisigner.Features.Firmas.Solicitud.Crear;

namespace Equisigner.Features.Firmas.Solicitud.CrearSolicitudesMasivas;

/// <summary>
/// Equivalente a <c>Solicitud.GenerarMasivo</c> del legacy: ejecuta <see cref="CrearSolicitudManejador"/>
/// por cada solicitud del lote, sin que un fallo individual detenga al resto. Con mas de 10
/// elementos procesa en lotes de 10, con hasta 5 tareas simultaneas (un scope de DI por tarea)
/// y una espera de 10 segundos tras cada grupo; con 10 o menos procesa de forma secuencial.
/// </summary>
public class CrearSolicitudesMasivasManejador(
    IServiceScopeFactory scopeFactory,
    ILogger<CrearSolicitudesMasivasManejador> logger)
{
    private const int TamanioLote = 10;
    private const int MaxConcurrente = 5;
    private const int EsperaSegundos = 10;

    public async Task<CrearSolicitudesMasivasRespuestaDto> EjecutarAsync(CrearSolicitudesMasivasSolicitudDto datos)
    {
        var solicitudes = datos.Solicitudes;
        var resultados = new ConcurrentBag<CrearSolicitudesMasivasItemResultadoDto>();

        logger.LogInformation("[CrearSolicitudesMasivas] Inicio. Total solicitudes: {Total}", solicitudes.Count);

        if (solicitudes.Count > TamanioLote)
        {
            var grupos = solicitudes.Chunk(TamanioLote).SelectMany(lote => lote.Chunk(MaxConcurrente)).ToList();
            var numGrupo = 0;
            foreach (var grupo in grupos)
            {
                numGrupo++;
                logger.LogInformation("[CrearSolicitudesMasivas] Grupo {NumGrupo}/{Total}: {Cant} tarea(s) simultanea(s).",
                    numGrupo, grupos.Count, grupo.Length);

                await Task.WhenAll(grupo.Select(s => Task.Run(async () => resultados.Add(await ProcesarAsync(s)))));

                if (numGrupo < grupos.Count)
                    await Task.Delay(TimeSpan.FromSeconds(EsperaSegundos));
            }
        }
        else
        {
            foreach (var solicitud in solicitudes)
                resultados.Add(await ProcesarAsync(solicitud));
        }

        var lista = resultados.ToList();
        var respuesta = new CrearSolicitudesMasivasRespuestaDto
        {
            Exitosos = lista.Count(r => r.Exitoso),
            Fallidos = lista.Count(r => !r.Exitoso),
            Resultados = lista
        };

        logger.LogInformation("[CrearSolicitudesMasivas] Fin. Exitosos: {Exitosos}, Con error: {Fallidos}",
            respuesta.Exitosos, respuesta.Fallidos);

        return respuesta;
    }

    private async Task<CrearSolicitudesMasivasItemResultadoDto> ProcesarAsync(CrearSolicitudSolicitudDto solicitud)
    {
        var resultado = new CrearSolicitudesMasivasItemResultadoDto { Identificacion = solicitud.Identificacion };
        try
        {
            using var scope = scopeFactory.CreateScope();
            var manejador = scope.ServiceProvider.GetRequiredService<CrearSolicitudManejador>();
            resultado.Solicitud = await manejador.EjecutarAsync(solicitud);
            resultado.Exitoso = true;
            resultado.Mensaje = "Éxito";
        }
        catch (Exception ex)
        {
            resultado.Exitoso = false;
            resultado.Mensaje = "Error inesperado: " + ex.Message;
            logger.LogError(ex, "[CrearSolicitudesMasivas] Error en solicitud '{Identificacion}'.", solicitud.Identificacion);
        }

        return resultado;
    }
}
