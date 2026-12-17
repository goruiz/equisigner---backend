using Equisigner.Features.Firmas.EtlMigracionDatos.Servicios;

namespace Equisigner.Features.Firmas.EtlMigracionDatos.ConsultarDiagnostico;

/// <summary>
/// Ejecuta el diagnóstico solo lectura del catálogo ETL de migración Equisigner:
/// conteo de registros de origen (legacy) vs. destino (esquema Equisigner), sin escribir datos.
/// </summary>
public class ConsultarDiagnosticoEtlManejador(IEtlMigradorServicio migradorServicio)
{
    /// <summary>Consulta conteos de una tabla por nombre destino o de todo el catalogo si se omite.</summary>
    public async Task<ConsultarDiagnosticoEtlRespuestaDto> EjecutarAsync(string? nombreTabla, CancellationToken cancellationToken)
    {
        var ejecucion = await migradorServicio.ConsultarDiagnosticoAsync(nombreTabla, cancellationToken);

        return new ConsultarDiagnosticoEtlRespuestaDto
        {
            FechaInicio = ejecucion.FechaInicio,
            FechaFin = ejecucion.FechaFin,
            Tablas = ejecucion.Resultados
                .Select(r => new ConsultarDiagnosticoEtlTablaDto
                {
                    NombreTablaDestino = r.NombreTablaDestino,
                    Detalle = string.Join("; ", r.Errores)
                })
                .ToList()
        };
    }
}
