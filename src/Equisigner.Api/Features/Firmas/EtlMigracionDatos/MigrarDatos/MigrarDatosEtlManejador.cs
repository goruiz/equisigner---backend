using Equisigner.Features.Firmas.EtlMigracionDatos.Servicios;
using Equisigner.Core.Excepciones;

namespace Equisigner.Features.Firmas.EtlMigracionDatos.MigrarDatos;

/// <summary>
/// Ejecuta la migracion ETL por tabla o del catalogo completo hacia el esquema Equisigner.
/// Valida previamente el token secreto configurado en <c>EtlMigracionEquisigner:TokenSeguridad</c>.
/// </summary>
public class MigrarDatosEtlManejador(IEtlMigradorServicio migradorServicio, IConfiguration configuracion)
{
    /// <summary>Valida el token y migra las tablas seleccionadas, devolviendo sus resultados y errores.</summary>
    public async Task<MigrarDatosEtlRespuestaDto> EjecutarAsync(
        MigrarDatosEtlSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        var tokenConfigurado = configuracion["EtlMigracionEquisigner:TokenSeguridad"];

        if (string.IsNullOrWhiteSpace(tokenConfigurado)
            || !Guid.TryParse(tokenConfigurado, out var tokenEsperado)
            || tokenEsperado == Guid.Empty
            || tokenEsperado != solicitud.TokenSeguridad)
        {
            throw new ReglaNegocioException("El token de seguridad proporcionado no es valido para ejecutar la migracion ETL.");
        }

        var ejecucion = await migradorServicio.MigrarTodoAsync(solicitud.TablasExcluidas, solicitud.NombreTabla, cancellationToken);

        return new MigrarDatosEtlRespuestaDto
        {
            FechaInicio = ejecucion.FechaInicio,
            FechaFin = ejecucion.FechaFin,
            Tablas = ejecucion.Resultados
                .Select(r => new MigrarDatosEtlTablaDto
                {
                    NombreTablaDestino = r.NombreTablaDestino,
                    TotalInsertados = r.TotalInsertados,
                    TotalActualizados = r.TotalActualizados,
                    TotalOmitidos = r.TotalOmitidos,
                    Errores = r.Errores
                })
                .ToList()
        };
    }
}
